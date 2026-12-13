using AbonelikSistemi.Web.Data;
using AbonelikSistemi.Web.Repositories;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace AbonelikSistemi.Tests;

public class DatabaseIntegrationTests
{
    private static string? GetTestConnectionString()
        => Environment.GetEnvironmentVariable("BMT311_TEST_DB");

    private static DbConnectionFactory CreateFactory(string connStr)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = connStr
            })
            .Build();
        return new DbConnectionFactory(config);
    }

    private static async Task ResetDatabaseAsync(DbConnectionFactory factory)
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "db"));
        var files = new[] { "01_schema.sql", "02_procedures_triggers.sql", "03_views.sql", "04_seed.sql" };

        await using var conn = await factory.OpenConnectionAsync();
        foreach (var file in files)
        {
            var sql = await File.ReadAllTextAsync(Path.Combine(root, file));
            await using var cmd = new NpgsqlCommand(sql, conn);
            await cmd.ExecuteNonQueryAsync();
        }
    }

    [Fact]
    public async Task LivePostgres_SchemaProceduresTriggersAndCrud_WorkEndToEnd()
    {
        var connStr = GetTestConnectionString();
        if (string.IsNullOrWhiteSpace(connStr))
        {
            // BMT311_TEST_DB ortam değişkeni ayarlandığında canlı PostgreSQL üzerinde çalışır.
            return;
        }

        await using var factory = CreateFactory(connStr);
        await ResetDatabaseAsync(factory);

        var kullaniciRepo = new KullaniciRepository(factory);
        var abonelikRepo = new AbonelikRepository(factory);
        var bolgeRepo = new BolgeRepository(factory);
        var adresRepo = new AdresRepository(factory);
        var raporRepo = new RaporRepository(factory);
        var dagitimRepo = new DagitimRepository(factory);
        var paketRepo = new PaketRepository(factory);

        // 1. Login & BCrypt şifre kontrolü
        var yonetici = await kullaniciRepo.ValidateLoginAsync("yonetici@dagitim.local", "Yonetici123!");
        Assert.NotNull(yonetici);
        Assert.Equal("YONETICI", yonetici.RolAdi);
        Assert.Null(await kullaniciRepo.ValidateLoginAsync("yonetici@dagitim.local", "YanlisSifre"));

        // 2. Yetkisiz rol (ABONE) onay veremez
        var unauthEx = await Assert.ThrowsAsync<PostgresException>(() =>
            abonelikRepo.OnaylaVeyaReddetAsync(2, 2, true));
        Assert.Contains("Yetkisiz işlem", unauthEx.MessageText);

        // 3. Kapasite sınırı (Çankaya kapasite = 2; seed'de 1 aktif var -> 2. onaylanır, 3. reddedilir)
        await abonelikRepo.OnaylaVeyaReddetAsync(2, yonetici.KullaniciId, true);
        var cankaya = await bolgeRepo.GetByIdAsync(1);
        Assert.NotNull(cankaya);
        Assert.Equal(2, cankaya.AktifAboneSayisi);

        // Yeni abone adresi Çankaya'ya ekle ve talep aç, onay kapasite dolu hatası vermeli
        var yeniAdresId = await adresRepo.CreateAsync(4, 1, "Ofis", "Kızılay Meydan No:5", "06420", false);
        await abonelikRepo.TalepOlusturAsync(4, yeniAdresId, 1);
        var talepler = await abonelikRepo.SearchDetayAsync(durum: "BEKLEMEDE", bolgeId: 1);
        var sonTalep = Assert.Single(talepler);

        var capEx = await Assert.ThrowsAsync<PostgresException>(() =>
            abonelikRepo.OnaylaVeyaReddetAsync(sonTalep.AbonelikId, yonetici.KullaniciId, true));
        Assert.Contains("kapasitesi dolu", capEx.MessageText);

        // 4. İptal & Trigger sayacı + log doğrulaması
        await abonelikRepo.IptalEtAsync(2, 3);
        cankaya = await bolgeRepo.GetByIdAsync(1);
        Assert.Equal(1, cankaya!.AktifAboneSayisi);

        var loglar = await raporRepo.GetAbonelikLoglariAsync(abonelikId: 2);
        Assert.Contains(loglar, l => l.IslemTipi == "UPDATE" && l.EskiDurum == "AKTIF" && l.YeniDurum == "IPTAL");

        // 5. Adres bölgesi değişiminde trg_adres_bolge_koruma sayaçları senkronize etmeli
        var kadikoyOnce = await bolgeRepo.GetByIdAsync(2);
        var niluferOnce = await bolgeRepo.GetByIdAsync(3);
        Assert.NotNull(kadikoyOnce);
        Assert.NotNull(niluferOnce);
        await adresRepo.UpdateAsync(3, 4, 3, "Ev", "Özlüce Bulvarı", "16120", true);
        var kadikoySonra = await bolgeRepo.GetByIdAsync(2);
        var niluferSonra = await bolgeRepo.GetByIdAsync(3);
        Assert.Equal(kadikoyOnce.AktifAboneSayisi - 1, kadikoySonra!.AktifAboneSayisi);
        Assert.Equal(niluferOnce.AktifAboneSayisi + 1, niluferSonra!.AktifAboneSayisi);

        // 6. Rapor görünümleri, arama ve dağıtım CRUD doğrulaması
        var ozet = await raporRepo.GetSistemOzetAsync();
        Assert.True(ozet.AktifAbonelikSayisi >= 2);
        Assert.NotEmpty(await raporRepo.GetBolgeDolulukRaporuAsync("Ankara"));
        Assert.NotEmpty(await raporRepo.GetPaketBolgeDagilimRaporuAsync());
        Assert.NotEmpty(await paketRepo.SearchAsync(arama: "Gazete", yayinTuru: "GAZETE"));
        var dagitimId = await dagitimRepo.CreateAsync(1, DateOnly.FromDateTime(DateTime.Today), "HAZIRLANIYOR", "Test kurye");
        await dagitimRepo.UpdateStatusAsync(dagitimId, "TESLIM_EDILDI", "Teslim edildi");
        await dagitimRepo.DeleteAsync(dagitimId);
    }
}
