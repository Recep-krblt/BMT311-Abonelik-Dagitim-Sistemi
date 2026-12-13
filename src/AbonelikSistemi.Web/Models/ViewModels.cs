using System.ComponentModel.DataAnnotations;

namespace AbonelikSistemi.Web.Models;

public sealed class LoginViewModel
{
    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    public string Eposta { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [MaxLength(72, ErrorMessage = "Şifre en fazla 72 karakter olabilir.")]
    public string Sifre { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public sealed class RegisterViewModel
{
    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50)]
    public string Soyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(100)]
    public string Eposta { get; set; } = string.Empty;

    [StringLength(15)]
    public string? Telefon { get; set; }

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [MinLength(6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
    [MaxLength(72, ErrorMessage = "Şifre en fazla 72 karakter olabilir.")]
    public string Sifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [Compare(nameof(Sifre), ErrorMessage = "Şifreler eşleşmiyor.")]
    public string SifreTekrar { get; set; } = string.Empty;
}

public sealed class AdminDashboardViewModel
{
    public SistemOzet Ozet { get; set; } = new();
    public List<AbonelikDetay> BekleyenTalepler { get; set; } = [];
    public List<Bolge> Bolgeler { get; set; } = [];
}

public sealed class AboneDashboardViewModel
{
    public List<AbonelikDetay> Abonelikler { get; set; } = [];
    public List<Adres> Adresler { get; set; } = [];
    public List<DagitimKaydi> SonDagitimlar { get; set; } = [];
}

public sealed class RaporlarViewModel
{
    public string? Arama { get; set; }
    public string? IslemTipi { get; set; }
    public int? LogAbonelikId { get; set; }
    public List<Bolge> BolgeDoluluklari { get; set; } = [];
    public List<PaketBolgeDagilimItem> PaketDagilimlari { get; set; } = [];
    public List<AbonelikLog> Loglar { get; set; } = [];
}
