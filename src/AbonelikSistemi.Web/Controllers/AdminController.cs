using AbonelikSistemi.Web.Models;
using AbonelikSistemi.Web.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AbonelikSistemi.Web.Controllers;

[Authorize(Roles = "YONETICI")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AdminController(
    RaporRepository raporRepo,
    AbonelikRepository abonelikRepo,
    BolgeRepository bolgeRepo,
    PaketRepository paketRepo,
    KullaniciRepository kullaniciRepo,
    AdresRepository adresRepo,
    DagitimRepository dagitimRepo) : BaseAppController
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var ct = HttpContext.RequestAborted;
        var ozetTask = raporRepo.GetSistemOzetAsync(ct);
        var bekleyenTask = abonelikRepo.SearchDetayAsync(durum: "BEKLEMEDE", ct: ct);
        var bolgelerTask = bolgeRepo.SearchAsync(ct: ct);
        await Task.WhenAll(ozetTask, bekleyenTask, bolgelerTask);

        var vm = new AdminDashboardViewModel
        {
            Ozet = ozetTask.Result,
            BekleyenTalepler = bekleyenTask.Result,
            Bolgeler = bolgelerTask.Result
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Onayla(int abonelikId, string? returnAction = nameof(Index))
    {
        var targetAction = returnAction is nameof(Index) or nameof(Abonelikler) ? returnAction : nameof(Index);
        if (abonelikId <= 0)
        {
            return Task.FromResult(RedirectWithError("Geçerli bir abonelik seçilmesi zorunludur.", targetAction));
        }

        return RunDbMutationAsync(
            () => abonelikRepo.OnaylaVeyaReddetAsync(abonelikId, CurrentUserId, onayla: true, ct: HttpContext.RequestAborted),
            $"#{abonelikId} numaralı abonelik onaylandı ve bölge sayacı güncellendi.",
            targetAction);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Reddet(int abonelikId, string? redNedeni, string? returnAction = nameof(Index))
    {
        var targetAction = returnAction is nameof(Index) or nameof(Abonelikler) ? returnAction : nameof(Index);
        if (abonelikId <= 0)
        {
            return Task.FromResult(RedirectWithError("Geçerli bir abonelik seçilmesi zorunludur.", targetAction));
        }

        return RunDbMutationAsync(
            () => abonelikRepo.OnaylaVeyaReddetAsync(abonelikId, CurrentUserId, onayla: false, redNedeni, HttpContext.RequestAborted),
            $"#{abonelikId} numaralı abonelik talebi reddedildi.",
            targetAction);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> SuresiDolanlariKapat()
        => RunDbMutationAsync(
            () => abonelikRepo.SuresiDolanlariGuncelleAsync(HttpContext.RequestAborted),
            "Süresi dolmuş aktif abonelikler SURESI_DOLDU durumuna çekildi.",
            nameof(Index));

    // --- BÖLGELER CRUD + ARAMA ---
    [HttpGet]
    public async Task<IActionResult> Bolgeler(string? q)
    {
        ViewBag.Arama = q;
        return View(await bolgeRepo.SearchAsync(q, HttpContext.RequestAborted));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> BolgeEkle(string? bolgeAdi, string? sehir, int maksKapasite)
    {
        if (string.IsNullOrWhiteSpace(bolgeAdi) || string.IsNullOrWhiteSpace(sehir))
        {
            return Task.FromResult(RedirectWithError("Bölge adı ve şehir alanları zorunludur.", nameof(Bolgeler)));
        }

        if (maksKapasite <= 0)
        {
            return Task.FromResult(RedirectWithError("Maksimum kapasite 1 veya daha büyük olmalıdır.", nameof(Bolgeler)));
        }

        return RunDbMutationAsync(
            () => bolgeRepo.CreateAsync(bolgeAdi, sehir, maksKapasite, HttpContext.RequestAborted),
            "Yeni dağıtım bölgesi eklendi.",
            nameof(Bolgeler));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> BolgeGuncelle(int bolgeId, string? bolgeAdi, string? sehir, int maksKapasite)
    {
        if (bolgeId <= 0)
        {
            return Task.FromResult(RedirectWithError("Geçerli bir bölge seçilmesi zorunludur.", nameof(Bolgeler)));
        }

        if (string.IsNullOrWhiteSpace(bolgeAdi) || string.IsNullOrWhiteSpace(sehir))
        {
            return Task.FromResult(RedirectWithError("Bölge adı ve şehir alanları zorunludur.", nameof(Bolgeler)));
        }

        if (maksKapasite <= 0)
        {
            return Task.FromResult(RedirectWithError("Maksimum kapasite 1 veya daha büyük olmalıdır.", nameof(Bolgeler)));
        }

        return RunDbMutationAsync(
            async () =>
            {
                var updated = await bolgeRepo.UpdateAsync(bolgeId, bolgeAdi, sehir, maksKapasite, HttpContext.RequestAborted);
                if (!updated) throw new ArgumentException("Güncellenecek bölge bulunamadı.");
            },
            "Bölge bilgileri güncellendi.",
            nameof(Bolgeler));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> BolgeSil(int bolgeId)
    {
        if (bolgeId <= 0)
        {
            return Task.FromResult(RedirectWithError("Geçerli bir bölge seçilmesi zorunludur.", nameof(Bolgeler)));
        }

        return RunDbMutationAsync(
            async () =>
            {
                var deleted = await bolgeRepo.DeleteAsync(bolgeId, HttpContext.RequestAborted);
                if (!deleted) throw new ArgumentException("Silinecek bölge bulunamadı.");
            },
            "Bölge silindi.",
            nameof(Bolgeler));
    }

    // --- YAYIN / KUTU PAKETLERİ CRUD + ARAMA ---
    [HttpGet]
    public async Task<IActionResult> Paketler(string? q, string? tur, string? periyot)
    {
        ViewBag.Arama = q;
        ViewBag.Tur = tur;
        ViewBag.Periyot = periyot;
        return View(await paketRepo.SearchAsync(q, tur, periyot, ct: HttpContext.RequestAborted));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> PaketEkle(string? paketAdi, string? yayinTuru, string? dagitimPeriyodu, int abonelikSuresiGun, decimal ucret, string? aciklama)
    {
        if (string.IsNullOrWhiteSpace(paketAdi) || string.IsNullOrWhiteSpace(yayinTuru) || string.IsNullOrWhiteSpace(dagitimPeriyodu))
        {
            return Task.FromResult(RedirectWithError("Paket adı, yayın türü ve dağıtım periyodu alanları zorunludur.", nameof(Paketler)));
        }

        if (abonelikSuresiGun <= 0 || ucret < 0)
        {
            return Task.FromResult(RedirectWithError("Abonelik süresi en az 1 gün olmalı ve ücret negatif olamaz.", nameof(Paketler)));
        }

        return RunDbMutationAsync(
            () => paketRepo.CreateAsync(paketAdi, yayinTuru, dagitimPeriyodu, abonelikSuresiGun, ucret, aciklama, true, HttpContext.RequestAborted),
            "Yeni yayın/kutu paketi eklendi.",
            nameof(Paketler));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> PaketGuncelle(int paketId, string? paketAdi, string? yayinTuru, string? dagitimPeriyodu, int abonelikSuresiGun, decimal ucret, string? aciklama, bool aktifMi)
    {
        if (paketId <= 0)
        {
            return Task.FromResult(RedirectWithError("Geçerli bir paket seçilmesi zorunludur.", nameof(Paketler)));
        }

        if (string.IsNullOrWhiteSpace(paketAdi) || string.IsNullOrWhiteSpace(yayinTuru) || string.IsNullOrWhiteSpace(dagitimPeriyodu))
        {
            return Task.FromResult(RedirectWithError("Paket adı, yayın türü ve dağıtım periyodu alanları zorunludur.", nameof(Paketler)));
        }

        if (abonelikSuresiGun <= 0 || ucret < 0)
        {
            return Task.FromResult(RedirectWithError("Abonelik süresi en az 1 gün olmalı ve ücret negatif olamaz.", nameof(Paketler)));
        }

        return RunDbMutationAsync(
            async () =>
            {
                var updated = await paketRepo.UpdateAsync(paketId, paketAdi, yayinTuru, dagitimPeriyodu, abonelikSuresiGun, ucret, aciklama, aktifMi, HttpContext.RequestAborted);
                if (!updated) throw new ArgumentException("Güncellenecek paket bulunamadı.");
            },
            "Paket bilgileri güncellendi.",
            nameof(Paketler));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> PaketSil(int paketId)
    {
        if (paketId <= 0)
        {
            return Task.FromResult(RedirectWithError("Geçerli bir paket seçilmesi zorunludur.", nameof(Paketler)));
        }

        return RunDbMutationAsync(
            async () =>
            {
                var deleted = await paketRepo.DeleteAsync(paketId, HttpContext.RequestAborted);
                if (!deleted) throw new ArgumentException("Silinecek paket bulunamadı.");
            },
            "Paket silindi.",
            nameof(Paketler));
    }

    // --- KULLANICILAR CRUD + ARAMA ---
    [HttpGet]
    public async Task<IActionResult> Kullanicilar(string? q, string? rol)
    {
        var ct = HttpContext.RequestAborted;
        ViewBag.Arama = q;
        ViewBag.Rol = rol;

        var rollerTask = kullaniciRepo.GetRollerAsync(ct);
        var kullanicilarTask = kullaniciRepo.SearchAsync(q, rol, limit: 200, ct: ct);
        await Task.WhenAll(rollerTask, kullanicilarTask);

        ViewBag.Roller = rollerTask.Result;
        return View(kullanicilarTask.Result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> KullaniciEkle(int rolId, string? ad, string? soyad, string? eposta, string? sifre, string? telefon)
    {
        if (rolId <= 0 || string.IsNullOrWhiteSpace(ad) || string.IsNullOrWhiteSpace(soyad) || string.IsNullOrWhiteSpace(eposta) || string.IsNullOrWhiteSpace(sifre))
        {
            return Task.FromResult(RedirectWithError("Rol, ad, soyad, e-posta ve şifre alanları zorunludur.", nameof(Kullanicilar)));
        }

        if (!IsValidEmail(eposta))
        {
            return Task.FromResult(RedirectWithError("Geçerli bir e-posta adresi girin.", nameof(Kullanicilar)));
        }

        if (!IsValidPasswordLength(sifre))
        {
            return Task.FromResult(RedirectWithError("Şifre 6 ile 72 karakter arasında olmalıdır.", nameof(Kullanicilar)));
        }

        return RunDbMutationAsync(
            () => kullaniciRepo.CreateAsync(rolId, ad, soyad, eposta, sifre, telefon, HttpContext.RequestAborted),
            "Yeni kullanıcı oluşturuldu.",
            nameof(Kullanicilar));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KullaniciGuncelle(int kullaniciId, int rolId, string? ad, string? soyad, string? eposta, string? telefon, bool aktifMi, string? yeniSifre)
    {
        if (kullaniciId <= 0 || rolId <= 0 || string.IsNullOrWhiteSpace(ad) || string.IsNullOrWhiteSpace(soyad) || string.IsNullOrWhiteSpace(eposta))
        {
            return RedirectWithError("Kullanıcı, rol, ad, soyad ve e-posta alanları zorunludur.", nameof(Kullanicilar));
        }

        if (!IsValidEmail(eposta))
        {
            return RedirectWithError("Geçerli bir e-posta adresi girin.", nameof(Kullanicilar));
        }

        if (!string.IsNullOrEmpty(yeniSifre) && (string.IsNullOrWhiteSpace(yeniSifre) || !IsValidPasswordLength(yeniSifre)))
        {
            return RedirectWithError("Yeni şifre boşluk olamaz ve 6 ile 72 karakter arasında olmalıdır.", nameof(Kullanicilar));
        }

        var ct = HttpContext.RequestAborted;
        if (kullaniciId == CurrentUserId)
        {
            if (!aktifMi)
            {
                return RedirectWithError("Kendi aktif yönetici hesabınızı pasife alamazsınız.", nameof(Kullanicilar));
            }

            var roller = await kullaniciRepo.GetRollerAsync(ct);
            var yoneticiRol = roller.FirstOrDefault(r => r.RolAdi == "YONETICI");
            if (yoneticiRol is null || rolId != yoneticiRol.RolId)
            {
                return RedirectWithError("Kendi yönetici rolünüzü değiştiremezsiniz.", nameof(Kullanicilar));
            }
        }

        return await RunDbMutationAsync(
            async () =>
            {
                var updated = await kullaniciRepo.UpdateAsync(kullaniciId, rolId, ad, soyad, eposta, telefon, aktifMi, yeniSifre, ct);
                if (!updated) throw new ArgumentException("Güncellenecek kullanıcı bulunamadı.");
            },
            "Kullanıcı bilgileri güncellendi.",
            nameof(Kullanicilar));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> KullaniciSil(int kullaniciId)
    {
        if (kullaniciId <= 0)
        {
            return Task.FromResult(RedirectWithError("Geçerli bir kullanıcı seçilmesi zorunludur.", nameof(Kullanicilar)));
        }

        if (kullaniciId == CurrentUserId)
        {
            return Task.FromResult(RedirectWithError("Kendi aktif yönetici hesabınızı silemezsiniz.", nameof(Kullanicilar)));
        }

        return RunDbMutationAsync(
            async () =>
            {
                var deleted = await kullaniciRepo.DeleteAsync(kullaniciId, HttpContext.RequestAborted);
                if (!deleted) throw new ArgumentException("Silinecek kullanıcı bulunamadı.");
            },
            "Kullanıcı silindi.",
            nameof(Kullanicilar));
    }

    // --- ADRESLER CRUD + ARAMA ---
    [HttpGet]
    public async Task<IActionResult> Adresler(string? q)
    {
        var ct = HttpContext.RequestAborted;
        ViewBag.Arama = q;

        var kullanicilarTask = kullaniciRepo.SearchAsync(limit: 200, ct: ct);
        var bolgelerTask = bolgeRepo.SearchAsync(ct: ct);
        var adreslerTask = adresRepo.SearchAsync(arama: q, ct: ct);
        await Task.WhenAll(kullanicilarTask, bolgelerTask, adreslerTask);

        ViewBag.Kullanicilar = kullanicilarTask.Result;
        ViewBag.Bolgeler = bolgelerTask.Result;
        return View(adreslerTask.Result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> AdresEkle(int kullaniciId, int bolgeId, string? adresBasligi, string? acikAdres, string? postaKodu, bool varsayilanMi)
    {
        if (kullaniciId <= 0 || bolgeId <= 0 || string.IsNullOrWhiteSpace(adresBasligi) || string.IsNullOrWhiteSpace(acikAdres))
        {
            return Task.FromResult(RedirectWithError("Kullanıcı, bölge, adres başlığı ve açık adres alanları zorunludur.", nameof(Adresler)));
        }

        return RunDbMutationAsync(
            () => adresRepo.CreateAsync(kullaniciId, bolgeId, adresBasligi, acikAdres, postaKodu, varsayilanMi, HttpContext.RequestAborted),
            "Teslimat adresi eklendi.",
            nameof(Adresler));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> AdresGuncelle(int adresId, int bolgeId, string? adresBasligi, string? acikAdres, string? postaKodu, bool varsayilanMi)
    {
        if (adresId <= 0 || bolgeId <= 0 || string.IsNullOrWhiteSpace(adresBasligi) || string.IsNullOrWhiteSpace(acikAdres))
        {
            return Task.FromResult(RedirectWithError("Adres, bölge, adres başlığı ve açık adres alanları zorunludur.", nameof(Adresler)));
        }

        return RunDbMutationAsync(
            async () =>
            {
                var updated = await adresRepo.UpdateAsync(adresId, ownerKullaniciId: null, bolgeId, adresBasligi, acikAdres, postaKodu, varsayilanMi, HttpContext.RequestAborted);
                if (!updated) throw new ArgumentException("Güncellenecek adres bulunamadı.");
            },
            "Adres bilgileri güncellendi.",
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
                var deleted = await adresRepo.DeleteAsync(adresId, ownerKullaniciId: null, HttpContext.RequestAborted);
                if (!deleted) throw new ArgumentException("Silinecek adres bulunamadı.");
            },
            "Adres silindi.",
            nameof(Adresler));
    }

    // --- ABONELİKLER YÖNETİMİ ---
    [HttpGet]
    public async Task<IActionResult> Abonelikler(string? q, string? durum, int? bolgeId)
    {
        var ct = HttpContext.RequestAborted;
        ViewBag.Arama = q;
        ViewBag.Durum = durum;
        ViewBag.BolgeId = bolgeId;

        var bolgelerTask = bolgeRepo.SearchAsync(ct: ct);
        var aboneliklerTask = abonelikRepo.SearchDetayAsync(q, durum, bolgeId, limit: 200, ct: ct);
        await Task.WhenAll(bolgelerTask, aboneliklerTask);

        ViewBag.Bolgeler = bolgelerTask.Result;
        return View(aboneliklerTask.Result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> AbonelikIptal(int abonelikId)
    {
        if (abonelikId <= 0)
        {
            return Task.FromResult(RedirectWithError("Geçerli bir abonelik seçilmesi zorunludur.", nameof(Abonelikler)));
        }

        return RunDbMutationAsync(
            () => abonelikRepo.IptalEtAsync(abonelikId, CurrentUserId, HttpContext.RequestAborted),
            $"#{abonelikId} numaralı abonelik iptal edildi.",
            nameof(Abonelikler));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> AbonelikSil(int abonelikId)
    {
        if (abonelikId <= 0)
        {
            return Task.FromResult(RedirectWithError("Geçerli bir abonelik seçilmesi zorunludur.", nameof(Abonelikler)));
        }

        return RunDbMutationAsync(
            async () =>
            {
                var deleted = await abonelikRepo.DeleteAsync(abonelikId, HttpContext.RequestAborted);
                if (!deleted) throw new ArgumentException("Silinecek abonelik bulunamadı.");
            },
            $"#{abonelikId} numaralı abonelik kaydı silindi.",
            nameof(Abonelikler));
    }

    // --- DAĞITIM KAYITLARI CRUD + ARAMA ---
    [HttpGet]
    public async Task<IActionResult> Dagitimlar(string? q, string? durum)
    {
        var ct = HttpContext.RequestAborted;
        ViewBag.Arama = q;
        ViewBag.Durum = durum;

        var aktifTask = abonelikRepo.SearchDetayAsync(durum: "AKTIF", ct: ct);
        var dagitimlarTask = dagitimRepo.SearchAsync(q, durum, limit: 200, ct: ct);
        await Task.WhenAll(aktifTask, dagitimlarTask);

        ViewBag.AktifAbonelikler = aktifTask.Result;
        return View(dagitimlarTask.Result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> DagitimEkle(int abonelikId, DateOnly dagitimTarihi, string? teslimDurumu, string? notlar)
    {
        if (abonelikId <= 0 || dagitimTarihi == default || string.IsNullOrWhiteSpace(teslimDurumu))
        {
            return Task.FromResult(RedirectWithError("Abonelik, dağıtım tarihi ve teslim durumu alanları zorunludur.", nameof(Dagitimlar)));
        }

        return RunDbMutationAsync(
            () => dagitimRepo.CreateAsync(abonelikId, dagitimTarihi, teslimDurumu, notlar, HttpContext.RequestAborted),
            "Dağıtım kaydı oluşturuldu.",
            nameof(Dagitimlar));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> DagitimGuncelle(int dagitimId, DateOnly? dagitimTarihi, string? teslimDurumu, string? notlar)
    {
        if (dagitimId <= 0 || string.IsNullOrWhiteSpace(teslimDurumu))
        {
            return Task.FromResult(RedirectWithError("Dağıtım kaydı ve teslim durumu alanları zorunludur.", nameof(Dagitimlar)));
        }

        if (dagitimTarihi.HasValue && dagitimTarihi.Value == default)
        {
            return Task.FromResult(RedirectWithError("Geçerli bir dağıtım tarihi girilmelidir.", nameof(Dagitimlar)));
        }

        return RunDbMutationAsync(
            async () =>
            {
                var updated = await dagitimRepo.UpdateStatusAsync(dagitimId, teslimDurumu, notlar, HttpContext.RequestAborted, dagitimTarihi);
                if (!updated) throw new ArgumentException("Güncellenecek dağıtım kaydı bulunamadı.");
            },
            "Dağıtım kaydı güncellendi.",
            nameof(Dagitimlar));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> DagitimSil(int dagitimId)
    {
        if (dagitimId <= 0)
        {
            return Task.FromResult(RedirectWithError("Geçerli bir dağıtım kaydı seçilmesi zorunludur.", nameof(Dagitimlar)));
        }

        return RunDbMutationAsync(
            async () =>
            {
                var deleted = await dagitimRepo.DeleteAsync(dagitimId, HttpContext.RequestAborted);
                if (!deleted) throw new ArgumentException("Silinecek dağıtım kaydı bulunamadı.");
            },
            "Dağıtım kaydı silindi.",
            nameof(Dagitimlar));
    }
}
