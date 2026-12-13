using AbonelikSistemi.Web.Models;
using AbonelikSistemi.Web.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AbonelikSistemi.Web.Controllers;

[Authorize(Roles = "ABONE")]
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
        var vm = new AboneDashboardViewModel
        {
            Abonelikler = await abonelikRepo.SearchDetayAsync(aboneId: CurrentUserId),
            Adresler = await adresRepo.SearchAsync(kullaniciId: CurrentUserId),
            SonDagitimlar = await dagitimRepo.SearchAsync(aboneId: CurrentUserId)
        };
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Paketler(string? q, string? tur, string? periyot)
    {
        ViewBag.Arama = q;
        ViewBag.Tur = tur;
        ViewBag.Periyot = periyot;
        ViewBag.Adresler = await adresRepo.SearchAsync(kullaniciId: CurrentUserId);
        ViewBag.Bolgeler = await bolgeRepo.SearchAsync();
        return View(await paketRepo.SearchAsync(q, tur, periyot, sadeceAktif: true));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> TalepOlustur(int adresId, int paketId)
        => RunDbMutationAsync(
            () => abonelikRepo.TalepOlusturAsync(CurrentUserId, adresId, paketId),
            "Abonelik talebiniz oluşturuldu ve yönetici onayına gönderildi.",
            nameof(Aboneliklerim));

    [HttpGet]
    public async Task<IActionResult> Adresler(string? q)
    {
        ViewBag.Arama = q;
        ViewBag.Bolgeler = await bolgeRepo.SearchAsync();
        return View(await adresRepo.SearchAsync(kullaniciId: CurrentUserId, arama: q));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> AdresEkle(int bolgeId, string adresBasligi, string acikAdres, string? postaKodu, bool varsayilanMi)
        => RunDbMutationAsync(
            () => adresRepo.CreateAsync(CurrentUserId, bolgeId, adresBasligi, acikAdres, postaKodu, varsayilanMi),
            "Teslimat adresiniz eklendi.",
            nameof(Adresler));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> AdresGuncelle(int adresId, int bolgeId, string adresBasligi, string acikAdres, string? postaKodu, bool varsayilanMi)
        => RunDbMutationAsync(
            async () =>
            {
                var updated = await adresRepo.UpdateAsync(adresId, CurrentUserId, bolgeId, adresBasligi, acikAdres, postaKodu, varsayilanMi);
                if (!updated) throw new ArgumentException("Adres bulunamadı veya güncelleme yetkiniz yok.");
            },
            "Adresiniz güncellendi.",
            nameof(Adresler));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> AdresSil(int adresId)
        => RunDbMutationAsync(
            async () =>
            {
                var deleted = await adresRepo.DeleteAsync(adresId, CurrentUserId);
                if (!deleted) throw new ArgumentException("Adres bulunamadı veya silme yetkiniz yok.");
            },
            "Adres silindi.",
            nameof(Adresler));

    [HttpGet]
    public async Task<IActionResult> Aboneliklerim(string? q, string? durum)
    {
        ViewBag.Arama = q;
        ViewBag.Durum = durum;
        return View(await abonelikRepo.SearchDetayAsync(q, durum, aboneId: CurrentUserId));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> IptalEt(int abonelikId)
        => RunDbMutationAsync(
            () => abonelikRepo.IptalEtAsync(abonelikId, CurrentUserId),
            $"#{abonelikId} numaralı aboneliğiniz iptal edildi.",
            nameof(Aboneliklerim));

    [HttpGet]
    public async Task<IActionResult> Dagitimlarim(string? q, string? durum)
    {
        ViewBag.Arama = q;
        ViewBag.Durum = durum;
        return View(await dagitimRepo.SearchAsync(q, durum, aboneId: CurrentUserId));
    }
}
