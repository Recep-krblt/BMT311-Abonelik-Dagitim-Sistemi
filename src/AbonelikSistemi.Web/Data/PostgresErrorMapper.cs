using Npgsql;

namespace AbonelikSistemi.Web.Data;

public static class PostgresErrorMapper
{
    public static string ToUserMessage(PostgresException ex)
    {
        return ex.SqlState switch
        {
            "P0001" => ex.MessageText,
            "23505" => "Bu kayıt zaten mevcut (benzersizlik kuralı ihlali).",
            "23503" => "Bu kayda bağlı kayıt bulunduğu için işlem tamamlanamadı (yabancı anahtar kısıtı). Silme yerine pasife almayı kullanabilirsiniz.",
            "23514" => ex.ConstraintName == "bolgeler_aktif_abone_sayisi_check"
                ? "Bölge kapasitesi sınırı aşıldı veya aktif abone sayısı geçersiz."
                : "Girilen değer veritabanı doğrulama kurallarına (CHECK) uymuyor.",
            "23502" => "Zorunlu alanlardan biri boş bırakıldı.",
            _ => $"Veritabanı hatası ({ex.SqlState}): {ex.MessageText}"
        };
    }
}
