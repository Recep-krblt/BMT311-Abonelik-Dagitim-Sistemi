using System.Net;
using System.Text.RegularExpressions;
using AbonelikSistemi.Web.Data;
using AbonelikSistemi.Web.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace AbonelikSistemi.Tests;

[Collection("LiveDb")]
public class WebSecurityAndValidationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public WebSecurityAndValidationTests(WebApplicationFactory<Program> factory)
    {
        var dbConn = Environment.GetEnvironmentVariable("BMT311_TEST_DB");
        _factory = string.IsNullOrWhiteSpace(dbConn)
            ? factory
            : factory.WithWebHostBuilder(b => b.UseSetting("ConnectionStrings:DefaultConnection", dbConn));
    }

    private static string ExtractAntiForgeryToken(string html)
    {
        var m = Regex.Match(html, @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""");
        Assert.True(m.Success, "Anti-forgery token input bulunamadı.");
        return m.Groups[1].Value;
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(string email, string password)
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
        var loginPage = await client.GetAsync("/Account/Login");
        loginPage.EnsureSuccessStatusCode();
        var token = ExtractAntiForgeryToken(await loginPage.Content.ReadAsStringAsync());

        var resp = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Eposta"] = email,
            ["Sifre"] = password
        }));
        Assert.Equal(HttpStatusCode.Redirect, resp.StatusCode);
        return client;
    }

    [Fact]
    public void PostgresErrorMapper_UnmappedSqlState_DoesNotLeakRawInternalMessage()
    {
        var internalEx = new PostgresException("relation \"secret_internal_tbl\" does not exist", "ERROR", "ERROR", "42P01");
        var mapped = PostgresErrorMapper.ToUserMessage(internalEx);
        Assert.DoesNotContain("secret_internal_tbl", mapped);

        var businessEx = new PostgresException("Çankaya bölgesi dağıtım kapasitesi dolu (2 / 2).", "ERROR", "ERROR", "P0001");
        Assert.Contains("kapasitesi dolu", PostgresErrorMapper.ToUserMessage(businessEx));
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task LoginEndpoint_EnforcesRateLimiting_AfterBurst()
    {
        var dbConn = Environment.GetEnvironmentVariable("BMT311_TEST_DB");
        if (string.IsNullOrWhiteSpace(dbConn)) return;

        // Isolated factory so burst does not exhaust shared IClassFixture rate-limiter quota
        using var burstFactory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(b => b.UseSetting("ConnectionStrings:DefaultConnection", dbConn));
        using var client = burstFactory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var getResp = await client.GetAsync("/Account/Login");
        var token = ExtractAntiForgeryToken(await getResp.Content.ReadAsStringAsync());

        HttpStatusCode lastStatus = HttpStatusCode.OK;
        for (int i = 0; i < 15; i++)
        {
            var resp = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["Eposta"] = "yonetici@dagitim.local",
                ["Sifre"] = "YanlisSifre!"
            }));
            lastStatus = resp.StatusCode;
            if (lastStatus == HttpStatusCode.TooManyRequests) break;
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, lastStatus);
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task AdminCrud_RejectsBlankOrMissingFields_Without500_AndAcceptsValidControl()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BMT311_TEST_DB"))) return;

        using var client = await CreateAuthenticatedClientAsync("yonetici@dagitim.local", "Yonetici123!");
        var bolgePage = await client.GetAsync("/Admin/Bolgeler");
        var token = ExtractAntiForgeryToken(await bolgePage.Content.ReadAsStringAsync());

        // Bug Repro 1: Whitespace-only bolgeAdi must NOT persist or crash with 500
        var blankResp = await client.PostAsync("/Admin/BolgeEkle", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["sehir"] = "Ankara",
            ["bolgeAdi"] = "   ",
            ["maksKapasite"] = "5"
        }));
        Assert.Equal(HttpStatusCode.Redirect, blankResp.StatusCode);

        // Bug Repro 2: Omitted required field must NOT throw NullReferenceException (500)
        var missingResp = await client.PostAsync("/Admin/BolgeEkle", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["sehir"] = "Ankara",
            ["maksKapasite"] = "5"
        }));
        Assert.Equal(HttpStatusCode.Redirect, missingResp.StatusCode);

        var afterBlankHtml = await client.GetStringAsync("/Admin/Bolgeler");
        Assert.Contains("zorunlu", afterBlankHtml, StringComparison.OrdinalIgnoreCase);

        // Valid Control: Legitimate region creation succeeds
        var uniqueRegion = $"TestBolge_{Guid.NewGuid():N}"[..20];
        var validResp = await client.PostAsync("/Admin/BolgeEkle", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["sehir"] = "Trabzon",
            ["bolgeAdi"] = uniqueRegion,
            ["maksKapasite"] = "8"
        }));
        Assert.Equal(HttpStatusCode.Redirect, validResp.StatusCode);
        var afterValidHtml = await client.GetStringAsync("/Admin/Bolgeler");
        Assert.Contains(uniqueRegion, afterValidHtml);
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task DeactivatedUserCookie_IsRejected_AndSecurityHeadersArePresent()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BMT311_TEST_DB"))) return;

        using var client = await CreateAuthenticatedClientAsync("burak@ornek.com", "Abone123!");
        var okResp = await client.GetAsync("/Abone");
        Assert.Equal(HttpStatusCode.OK, okResp.StatusCode);
        Assert.True(okResp.Headers.TryGetValues("Content-Security-Policy", out _), "CSP başlığı eksik.");
        Assert.Contains("no-store", okResp.Headers.CacheControl?.ToString() ?? string.Empty);

        // Deactivate burak@ornek.com (id=6) in DB, then verify existing cookie is rejected!
        using var scope = _factory.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<KullaniciRepository>();
        var burak = await repo.GetByIdAsync(6);
        Assert.NotNull(burak);
        try
        {
            await repo.UpdateAsync(burak.KullaniciId, burak.RolId, burak.Ad, burak.Soyad, burak.Eposta, burak.Telefon, aktifMi: false);
            var staleResp = await client.GetAsync("/Abone");
            Assert.Equal(HttpStatusCode.Redirect, staleResp.StatusCode);
            Assert.Contains("/Account/Login", staleResp.Headers.Location?.ToString() ?? string.Empty);
        }
        finally
        {
            await repo.UpdateAsync(burak.KullaniciId, burak.RolId, burak.Ad, burak.Soyad, burak.Eposta, burak.Telefon, aktifMi: true);
        }
    }
}
