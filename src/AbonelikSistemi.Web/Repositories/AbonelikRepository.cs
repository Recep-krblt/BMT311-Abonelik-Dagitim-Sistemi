using AbonelikSistemi.Web.Data;
using AbonelikSistemi.Web.Models;
using Npgsql;

namespace AbonelikSistemi.Web.Repositories;

public sealed class AbonelikRepository(DbConnectionFactory db)
{
    public async Task<List<AbonelikDetay>> SearchDetayAsync(
        string? arama = null,
        string? durum = null,
        int? bolgeId = null,
        int? aboneId = null,
        int? limit = null,
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT abonelik_id, abone_id, abone_ad_soyad, abone_eposta, adres_id, adres_basligi,
                   acik_adres, bolge_id, sehir, bolge_adi, aktif_abone_sayisi, maks_kapasite,
                   paket_id, paket_adi, yayin_turu, dagitim_periyodu, ucret, durum,
                   talep_tarihi, baslangic_tarihi, bitis_tarihi, red_nedeni, onaylayan_id, onaylayan_ad_soyad
            FROM vw_abonelik_detay
            WHERE (@aboneId IS NULL OR abone_id = @aboneId)
              AND (@bolgeId IS NULL OR bolge_id = @bolgeId)
              AND (@durum = '' OR durum = @durum)
              AND (@arama = '' OR LOWER(abone_ad_soyad) LIKE @desen
                   OR LOWER(abone_eposta) LIKE @desen
                   OR LOWER(paket_adi) LIKE @desen
                   OR LOWER(bolge_adi) LIKE @desen
                   OR LOWER(sehir) LIKE @desen)
            ORDER BY CASE WHEN durum = 'BEKLEMEDE' THEN 0 ELSE 1 END, talep_tarihi DESC
            LIMIT @limit;
            """;

        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.AddNullableInt("aboneId", aboneId);
        cmd.AddNullableInt("bolgeId", bolgeId);
        cmd.Parameters.AddWithValue("durum", durum?.Trim() ?? string.Empty);
        cmd.AddSearchFilter(arama);
        cmd.AddNullableInt("limit", limit);

        var list = new List<AbonelikDetay>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(MapDetay(reader));
        }
        return list;
    }

    public async Task TalepOlusturAsync(int kullaniciId, int adresId, int paketId, CancellationToken ct = default)
    {
        const string sql = "CALL sp_abonelik_talep_olustur(@kullaniciId, @adresId, @paketId);";
        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("kullaniciId", kullaniciId);
        cmd.Parameters.AddWithValue("adresId", adresId);
        cmd.Parameters.AddWithValue("paketId", paketId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task OnaylaVeyaReddetAsync(int abonelikId, int yoneticiId, bool onayla, string? redNedeni = null, CancellationToken ct = default)
    {
        const string sql = "CALL sp_abonelik_onayla(@abonelikId, @yoneticiId, @onayla, @redNedeni);";
        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("abonelikId", abonelikId);
        cmd.Parameters.AddWithValue("yoneticiId", yoneticiId);
        cmd.Parameters.AddWithValue("onayla", onayla);
        cmd.AddNullableVarchar("redNedeni", redNedeni);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task IptalEtAsync(int abonelikId, int isteyenKullaniciId, CancellationToken ct = default)
    {
        const string sql = "CALL sp_abonelik_iptal(@abonelikId, @isteyenId);";
        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("abonelikId", abonelikId);
        cmd.Parameters.AddWithValue("isteyenId", isteyenKullaniciId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task SuresiDolanlariGuncelleAsync(CancellationToken ct = default)
    {
        const string sql = "CALL sp_suresi_dolanlari_guncelle();";
        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<bool> DeleteAsync(int abonelikId, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM abonelikler WHERE abonelik_id = @id;";
        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", abonelikId);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    private static AbonelikDetay MapDetay(NpgsqlDataReader r) => new()
    {
        AbonelikId = r.GetInt32(0),
        AboneId = r.GetInt32(1),
        AboneAdSoyad = r.GetString(2),
        AboneEposta = r.GetString(3),
        AdresId = r.GetInt32(4),
        AdresBasligi = r.GetString(5),
        AcikAdres = r.GetString(6),
        BolgeId = r.GetInt32(7),
        Sehir = r.GetString(8),
        BolgeAdi = r.GetString(9),
        AktifAboneSayisi = r.GetInt32(10),
        MaksKapasite = r.GetInt32(11),
        PaketId = r.GetInt32(12),
        PaketAdi = r.GetString(13),
        YayinTuru = r.GetString(14),
        DagitimPeriyodu = r.GetString(15),
        Ucret = r.GetDecimal(16),
        Durum = r.GetString(17),
        TalepTarihi = r.GetDateTime(18),
        BaslangicTarihi = r.IsDBNull(19) ? null : r.GetFieldValue<DateOnly>(19),
        BitisTarihi = r.IsDBNull(20) ? null : r.GetFieldValue<DateOnly>(20),
        RedNedeni = r.IsDBNull(21) ? null : r.GetString(21),
        OnaylayanId = r.IsDBNull(22) ? null : r.GetInt32(22),
        OnaylayanAdSoyad = r.GetString(23)
    };
}
