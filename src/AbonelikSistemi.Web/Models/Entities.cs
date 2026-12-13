namespace AbonelikSistemi.Web.Models;

public sealed class Rol
{
    public int RolId { get; set; }
    public string RolAdi { get; set; } = string.Empty;
    public string? Aciklama { get; set; }
}

public sealed class Kullanici
{
    public int KullaniciId { get; set; }
    public int RolId { get; set; }
    public string RolAdi { get; set; } = string.Empty;
    public string Ad { get; set; } = string.Empty;
    public string Soyad { get; set; } = string.Empty;
    public string Eposta { get; set; } = string.Empty;
    public string SifreHash { get; set; } = string.Empty;
    public string? Telefon { get; set; }
    public bool AktifMi { get; set; } = true;
    public DateTime KayitTarihi { get; set; }

    public string AdSoyad => $"{Ad} {Soyad}".Trim();
}

public sealed class Bolge
{
    public int BolgeId { get; set; }
    public string BolgeAdi { get; set; } = string.Empty;
    public string Sehir { get; set; } = string.Empty;
    public int MaksKapasite { get; set; }
    public int AktifAboneSayisi { get; set; }

    public int KalanKapasite => Math.Max(0, MaksKapasite - AktifAboneSayisi);
    public decimal DolulukYuzdesi => MaksKapasite > 0
        ? Math.Round((decimal)AktifAboneSayisi / MaksKapasite * 100m, 1)
        : 0m;
}

public sealed class Adres
{
    public int AdresId { get; set; }
    public int KullaniciId { get; set; }
    public string? KullaniciAdSoyad { get; set; }
    public int BolgeId { get; set; }
    public string? Sehir { get; set; }
    public string? BolgeAdi { get; set; }
    public string AdresBasligi { get; set; } = string.Empty;
    public string AcikAdres { get; set; } = string.Empty;
    public string? PostaKodu { get; set; }
    public bool VarsayilanMi { get; set; }
}

public sealed class YayinPaket
{
    public int PaketId { get; set; }
    public string PaketAdi { get; set; } = string.Empty;
    public string YayinTuru { get; set; } = "GAZETE";
    public string DagitimPeriyodu { get; set; } = "AYLIK";
    public int AbonelikSuresiGun { get; set; } = 30;
    public decimal Ucret { get; set; }
    public string? Aciklama { get; set; }
    public bool AktifMi { get; set; } = true;
}

public sealed class AbonelikDetay
{
    public int AbonelikId { get; set; }
    public int AboneId { get; set; }
    public string AboneAdSoyad { get; set; } = string.Empty;
    public string AboneEposta { get; set; } = string.Empty;
    public int AdresId { get; set; }
    public string AdresBasligi { get; set; } = string.Empty;
    public string AcikAdres { get; set; } = string.Empty;
    public int BolgeId { get; set; }
    public string Sehir { get; set; } = string.Empty;
    public string BolgeAdi { get; set; } = string.Empty;
    public int AktifAboneSayisi { get; set; }
    public int MaksKapasite { get; set; }
    public int PaketId { get; set; }
    public string PaketAdi { get; set; } = string.Empty;
    public string YayinTuru { get; set; } = string.Empty;
    public string DagitimPeriyodu { get; set; } = string.Empty;
    public decimal Ucret { get; set; }
    public string Durum { get; set; } = "BEKLEMEDE";
    public DateTime TalepTarihi { get; set; }
    public DateOnly? BaslangicTarihi { get; set; }
    public DateOnly? BitisTarihi { get; set; }
    public string? RedNedeni { get; set; }
    public int? OnaylayanId { get; set; }
    public string OnaylayanAdSoyad { get; set; } = "-";
}

public sealed class DagitimKaydi
{
    public int DagitimId { get; set; }
    public int AbonelikId { get; set; }
    public string? AboneAdSoyad { get; set; }
    public string? PaketAdi { get; set; }
    public string? BolgeTamAd { get; set; }
    public string? AcikAdres { get; set; }
    public DateOnly DagitimTarihi { get; set; }
    public string TeslimDurumu { get; set; } = "HAZIRLANIYOR";
    public string? Notlar { get; set; }
}

public sealed class AbonelikLog
{
    public int LogId { get; set; }
    public int AbonelikId { get; set; }
    public string IslemTipi { get; set; } = string.Empty;
    public string? EskiDurum { get; set; }
    public string? YeniDurum { get; set; }
    public DateTime LogZamani { get; set; }
}

public sealed class PaketBolgeDagilimItem
{
    public int BolgeId { get; set; }
    public string Sehir { get; set; } = string.Empty;
    public string BolgeAdi { get; set; } = string.Empty;
    public int PaketId { get; set; }
    public string PaketAdi { get; set; } = string.Empty;
    public string YayinTuru { get; set; } = string.Empty;
    public string DagitimPeriyodu { get; set; } = string.Empty;
    public int AktifAdet { get; set; }
    public decimal ToplamPaketTutari { get; set; }
}

public sealed class SistemOzet
{
    public int ToplamKullanici { get; set; }
    public int ToplamBolge { get; set; }
    public int ToplamPaket { get; set; }
    public int BekleyenTalepSayisi { get; set; }
    public int AktifAbonelikSayisi { get; set; }
    public int ToplamDagitimKaydi { get; set; }
}
