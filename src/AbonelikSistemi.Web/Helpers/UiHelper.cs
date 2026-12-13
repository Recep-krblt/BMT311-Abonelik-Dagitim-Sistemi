namespace AbonelikSistemi.Web.Helpers;

public static class UiHelper
{
    public static string AbonelikBadgeClass(string durum) => durum switch
    {
        "AKTIF" => "badge-aktif",
        "BEKLEMEDE" => "badge-beklemede",
        "REDDEDILDI" => "badge-red",
        "IPTAL" => "badge-iptal",
        "SURESI_DOLDU" => "badge-suresi",
        _ => "badge-muted"
    };

    public static string DagitimBadgeClass(string durum) => durum switch
    {
        "TESLIM_EDILDI" => "badge-teslim",
        "DAGITIMDA" => "badge-dagitim",
        "HAZIRLANIYOR" => "badge-hazir",
        "IPTAL" => "badge-iptal",
        _ => "badge-muted"
    };

    public static string CapacityFillClass(decimal yuzde)
    {
        if (yuzde >= 100m) return "cap-fill full";
        if (yuzde >= 75m) return "cap-fill warn";
        return "cap-fill";
    }

    public static string DurumMetni(string durum) => durum switch
    {
        "BEKLEMEDE" => "Beklemede",
        "AKTIF" => "Aktif",
        "REDDEDILDI" => "Reddedildi",
        "IPTAL" => "İptal",
        "SURESI_DOLDU" => "Süresi Doldu",
        "HAZIRLANIYOR" => "Hazırlanıyor",
        "DAGITIMDA" => "Dağıtımda",
        "TESLIM_EDILDI" => "Teslim Edildi",
        _ => durum
    };

    public static string TurMetni(string tur) => tur switch
    {
        "GAZETE" => "Gazete",
        "DERGI" => "Dergi",
        "KUTU" => "Kutu",
        _ => tur
    };

    public static string PeriyotMetni(string periyot) => periyot switch
    {
        "GUNLUK" => "Günlük",
        "HAFTALIK" => "Haftalık",
        "AYLIK" => "Aylık",
        _ => periyot
    };
}
