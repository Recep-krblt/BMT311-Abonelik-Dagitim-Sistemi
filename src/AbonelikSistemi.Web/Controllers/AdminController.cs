using AbonelikSistemi.Web.Models;
using AbonelikSistemi.Web.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AbonelikSistemi.Web.Controllers;

[Authorize(Roles = "YONETICI")]
public sealed class AdminController(
    RaporRepository raporRepo,
    AbonelikRepository abonelikRepo,
    BolgeRepository bolgeRepo,
    PaketRepository paketRepo,
    KullaniciRepository kullaniciRepo,
    DagitimRepository dagitimRepo) : BaseAppController
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var vm = new AdminDashboardViewModel
        {
            Ozet = await raporRepo.GetSistemOzetAsync(),
            BekleyenTalepler = await abonelikRepo.SearchDetayAsync(durum: "BEKLEMEDE"),
            Bolgeler = await bolgeRepo.SearchAsync()
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Onayla(int abonelikId, string? returnAction = nameof(Index))
        => RunDbMutationAsync(
            () => abonelikRepo.OnaylaVeyaReddetAsync(abonelikId, CurrentUserId, onayla: true),
            $"#{abonelikId} numaralı abonelik onaylandı ve bölge sayacı güncellendi.",
            returnAction ?? nameof(Index));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Reddet(int abonelikId, string? redNedeni, string? returnAction = nameof(Index))
        => RunDbMutationAsync(
            () => abonelikRepo.OnaylaVeyaReddetAsync(abonelikId, CurrentUserId, onayla: false, redNedeni),
            $"#{abonelikId} numaralı abonelik talebi reddedildi.",
            returnAction ?? nameof(Index));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> SuresiDolanlariKapat()
        => RunDbMutationAsync(
            () => abonelikRepo.SuresiDolanlariGuncelleAsync(),
            "Süresi dolmuş aktif abonelikler SURESI_DOLDU durumuna çekildi.",
            nameof(Index));

    // --- BÖLGELER CRUD + ARAMA ---
    [HttpGet]
    public async Task<IActionResult> Bolgeler(string? q)
    {
        ViewBag.Arama = q;
        return View(await bolgeRepo.SearchAsync(q));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> BolgeEkle(string bolgeAdi, string sehir, int maksKapasite)
        => RunDbMutationAsync(
            () => bolgeRepo.CreateAsync(bolgeAdi, sehir, maksKapasite),
            "Yeni dağıtım bölgesi eklendi.",
            nameof(Bolgeler));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> BolgeGuncelle(int bolgeId, string bolgeAdi, string sehir, int maksKapasite)
        => RunDbMutationAsync(
            () => bolgeRepo.UpdateAsync(bolgeId, bolgeAdi, sehir, maksKapasite),
            "Bölge bilgileri güncellendi.",
            nameof(Bolgeler));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> BolgeSil(int bolgeId)
        => RunDbMutationAsync(
            () => bolgeRepo.DeleteAsync(bolgeId),
            "Bölge silindi.",
            nameof(Bolgeler));

    // --- YAYIN / KUTU PAKETLERİ CRUD + ARAMA ---
    [HttpGet]
    public async Task<IActionResult> Paketler(string? q, string? tur, string? periyot)
    {
        ViewBag.Arama = q;
        ViewBag.Tur = tur;
        ViewBag.Periyot = periyot;
        return View(await paketRepo.SearchAsync(q, tur, periyot));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> PaketEkle(string paketAdi, string yayinTuru, string dagitimPeriyodu, int abonelikSuresiGun, decimal ucret, string? aciklama)
        => RunDbMutationAsync(
            () => paketRepo.CreateAsync(paketAdi, yayinTuru, dagitimPeriyodu, abonelikSuresiGun, ucret, aciklama, true),
            "Yeni yayın/kutu paketi eklendi.",
            nameof(Paketler));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> PaketGuncelle(int paketId, string paketAdi, string yayinTuru, string dagitimPeriyodu, int abonelikSuresiGun, decimal ucret, string? aciklama, bool aktifMi)
        => RunDbMutationAsync(
            () => paketRepo.UpdateAsync(paketId, paketAdi, yayinTuru, dagitimPeriyodu, abonelikSuresiGun, ucret, aciklama, aktifMi),
            "Paket bilgileri güncellendi.",
            nameof(Paketler));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> PaketSil(int paketId)
        => RunDbMutationAsync(
            () => paketRepo.DeleteAsync(paketId),
            "Paket silindi.",
            nameof(Paketler));

    // --- KULLANICILAR CRUD + ARAMA ---
    [HttpGet]
    public async Task<IActionResult> Kullanicilar(string? q, string? rol)
    {
        ViewBag.Arama = q;
        ViewBag.Rol = rol;
        ViewBag.Roller = await kullaniciRepo.GetRollerAsync();
        return View(await kullaniciRepo.SearchAsync(q, rol));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> KullaniciEkle(int rolId, string ad, string soyad, string eposta, string sifre, string? telefon)
        => RunDbMutationAsync(
            () => kullaniciRepo.CreateAsync(rolId, ad, soyad, eposta, sifre, telefon),
            "Yeni kullanıcı oluşturuldu.",
            nameof(Kullanicilar));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> KullaniciGuncelle(int kullaniciId, int rolId, string ad, string soyad, string eposta, string? telefon, bool aktifMi, string? yeniSifre)
        => RunDbMutationAsync(
            () => kullaniciRepo.UpdateAsync(kullaniciId, rolId, ad, soyad, eposta, telefon, aktifMi, yeniSifre),
            "Kullanıcı bilgileri güncellendi.",
            nameof(Kullanicilar));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> KullaniciSil(int kullaniciId)
    {
        if (kullaniciId == CurrentUserId)
        {
            TempData["Error"] = "Kendi aktif yönetici hesabınızı silemezsiniz.";
            return Task.FromResult<IActionResult>(RedirectToAction(nameof(Kullanicilar)));
        }

        return RunDbMutationAsync(
            () => kullaniciRepo.DeleteAsync(kullaniciId),
            "Kullanıcı silindi.",
            nameof(Kullanicilar));
    }

    // --- ABONELİKLER YÖNETİMİ ---
    [HttpGet]
    public async Task<IActionResult> Abonelikler(string? q, string? durum, int? bolgeId)
    {
        ViewBag.Arama = q;
        ViewBag.Durum = durum;
        ViewBag.BolgeId = bolgeId;
        ViewBag.Bolgeler = await bolgeRepo.SearchAsync();
        return View(await abonelikRepo.SearchDetayAsync(q, durum, bolgeId));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> AbonelikIptal(int abonelikId)
        => RunDbMutationAsync(
            () => abonelikRepo.IptalEtAsync(abonelikId, CurrentUserId),
            $"#{abonelikId} numaralı abonelik iptal edildi.",
            nameof(Abonelikler));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> AbonelikSil(int abonelikId)
        => RunDbMutationAsync(
            () => abonelikRepo.DeleteAsync(abonelikId),
            $"#{abonelikId} numaralı abonelik kaydı silindi.",
            nameof(Abonelikler));

    // --- DAĞITIM KAYITLARI CRUD + ARAMA ---
    [HttpGet]
    public async Task<IActionResult> Dagitimlar(string? q, string? durum)
    {
        ViewBag.Arama = q;
        ViewBag.Durum = durum;
        ViewBag.AktifAbonelikler = await abonelikRepo.SearchDetayAsync(durum: "AKTIF");
        return View(await dagitimRepo.SearchAsync(q, durum));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> DagitimEkle(int abonelikId, DateOnly dagitimTarihi, string teslimDurumu, string? notlar)
        => RunDbMutationAsync(
            () => dagitimRepo.CreateAsync(abonelikId, dagitimTarihi, teslimDurumu, notlar),
            "Dağıtım kaydı oluşturuldu.",
            nameof(Dagitimlar));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> DagitimGuncelle(int dagitimId, string teslimDurumu, string? notlar)
        => RunDbMutationAsync(
            () => dagitimRepo.UpdateStatusAsync(dagitimId, teslimDurumu, notlar),
            "Dağıtım teslim durumu güncellendi.",
            nameof(Dagitimlar));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> DagitimSil(int dagitimId)
        => RunDbMutationAsync(
            () => dagitimRepo.DeleteAsync(dagitimId),
            "Dağıtım kaydı silindi.",
            nameof(Dagitimlar));
}
