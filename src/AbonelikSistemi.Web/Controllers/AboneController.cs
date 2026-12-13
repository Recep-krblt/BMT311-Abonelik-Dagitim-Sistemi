using AbonelikSistemi.Web.Models;
using AbonelikSistemi.Web.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AbonelikSistemi.Web.Controllers;

[Authorize(Roles = "ABONE")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AboneController(
    AbonelikRepository abonelikRepo,
    AdresRepository adresRepo,
    PaketRepository paketRepo,
    BolgeRepository bolgeRepo,
    DagitimRepository dagitimRepo) : BaseAppController
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var ct = HttpContext.RequestAborted;
        var userId = CurrentUserId;
        var aboneliklerTask = abonelikRepo.SearchDetayAsync(aboneId: userId, ct: ct);
        var adreslerTask = adresRepo.SearchAsync(kullaniciId: userId, ct: ct);
        var dagitimlarTask = dagitimRepo.SearchAsync(aboneId: userId, ct: ct);
        await Task.WhenAll(aboneliklerTask, adreslerTask, dagitimlarTask);

        var vm = new AboneDashboardViewModel
        {
            Abonelikler = aboneliklerTask.Result,
            Adresler = adreslerTask.Result,
            SonDagitimlar = dagitimlarTask.Result
        };
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Paketler(string? q, string? tur, string? periyot)
    {
        var ct = HttpContext.RequestAborted;
        ViewBag.Arama = q;
        ViewBag.Tur = tur;
        ViewBag.Periyot = periyot;

        var adreslerTask = adresRepo.SearchAsync(kullaniciId: CurrentUserId, ct: ct);
        var bolgelerTask = bolgeRepo.SearchAsync(ct: ct);
        var paketlerTask = paketRepo.SearchAsync(q, tur, periyot, sadeceAktif: true, ct: ct);
        await Task.WhenAll(adreslerTask, bolgelerTask, paketlerTask);

        ViewBag.Adresler = adreslerTask.Result;
        ViewBag.Bolgeler = bolgelerTask.Result;
        return View(paketlerTask.Result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> TalepOlustur(int adresId, int paketId)
    {
        if (adresId <= 0 || paketId <= 0)
        {
            return Task.FromResult(RedirectWithError("Adres ve yayın paketi seçimi zorunludur.", nameof(Aboneliklerim)));
        }

        return RunDbMutationAsync(
            () => abonelikRepo.TalepOlusturAsync(CurrentUserId, adresId, paketId, HttpContext.RequestAborted),
            "Abonelik talebiniz oluşturuldu ve yönetici onayına gönderildi.",
            nameof(Aboneliklerim));
    }

    [HttpGet]
    public async Task<IActionResult> Adresler(string? q)
    {
        var ct = HttpContext.RequestAborted;
        ViewBag.Arama = q;

        var bolgelerTask = bolgeRepo.SearchAsync(ct: ct);
        var adreslerTask = adresRepo.SearchAsync(kullaniciId: CurrentUserId, arama: q, ct: ct);
        await Task.WhenAll(bolgelerTask, adreslerTask);

        ViewBag.Bolgeler = bolgelerTask.Result;
        return View(adreslerTask.Result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> AdresEkle(int bolgeId, string? adresBasligi, string? acikAdres, string? postaKodu, bool varsayilanMi)
    {
        if (bolgeId <= 0)
        {
            return Task.FromResult(RedirectWithError("Dağıtım bölgesi seçimi zorunludur.", nameof(Adresler)));
        }

        if (string.IsNullOrWhiteSpace(adresBasligi) || string.IsNullOrWhiteSpace(acikAdres))
        {
            return Task.FromResult(RedirectWithError("Adres başlığı ve açık adres alanları zorunludur.", nameof(Adresler)));
        }

        return RunDbMutationAsync(
            () => adresRepo.CreateAsync(CurrentUserId, bolgeId, adresBasligi, acikAdres, postaKodu, varsayilanMi, HttpContext.RequestAborted),
            "Teslimat adresiniz eklendi.",
            nameof(Adresler));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> AdresGuncelle(int adresId, int bolgeId, string? adresBasligi, string? acikAdres, string? postaKodu, bool varsayilanMi)
    {
        if (adresId <= 0 || bolgeId <= 0)
        {
            return Task.FromResult(RedirectWithError("Adres ve dağıtım bölgesi seçimi zorunludur.", nameof(Adresler)));
        }

        if (string.IsNullOrWhiteSpace(adresBasligi) || string.IsNullOrWhiteSpace(acikAdres))
        {
            return Task.FromResult(RedirectWithError("Adres başlığı ve açık adres alanları zorunludur.", nameof(Adresler)));
        }

        return RunDbMutationAsync(
            async () =>
            {
                var updated = await adresRepo.UpdateAsync(adresId, CurrentUserId, bolgeId, adresBasligi, acikAdres, postaKodu, varsayilanMi, HttpContext.RequestAborted);
                if (!updated) throw new ArgumentException("Adres bulunamadı veya güncelleme yetkiniz yok.");
            },
            "Adresiniz güncellendi.",
            nameof(Adresler));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> AdresSil(int adresId)
    {
        if (adresId <= 0)
        {
            return Task.FromResult(RedirectWithError("Geçerli bir adres seçilmesi zorunludur.", nameof(Adresler)));
        }

        return RunDbMutationAsync(
            async () =>
            {
                var deleted = await adresRepo.DeleteAsync(adresId, CurrentUserId, HttpContext.RequestAborted);
                if (!deleted) throw new ArgumentException("Adres bulunamadı veya silme yetkiniz yok.");
            },
            "Adres silindi.",
            nameof(Adresler));
    }

    [HttpGet]
    public async Task<IActionResult> Aboneliklerim(string? q, string? durum)
    {
        ViewBag.Arama = q;
        ViewBag.Durum = durum;
        return View(await abonelikRepo.SearchDetayAsync(q, durum, aboneId: CurrentUserId, ct: HttpContext.RequestAborted));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> IptalEt(int abonelikId)
    {
        if (abonelikId <= 0)
        {
            return Task.FromResult(RedirectWithError("Geçerli bir abonelik seçilmesi zorunludur.", nameof(Aboneliklerim)));
        }

        return RunDbMutationAsync(
            () => abonelikRepo.IptalEtAsync(abonelikId, CurrentUserId, HttpContext.RequestAborted),
            $"#{abonelikId} numaralı aboneliğiniz iptal edildi.",
            nameof(Aboneliklerim));
    }

    [HttpGet]
    public async Task<IActionResult> Dagitimlarim(string? q, string? durum)
    {
        ViewBag.Arama = q;
        ViewBag.Durum = durum;
        return View(await dagitimRepo.SearchAsync(q, durum, aboneId: CurrentUserId, ct: HttpContext.RequestAborted));
    }
}
