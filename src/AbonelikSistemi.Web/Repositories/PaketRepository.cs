using AbonelikSistemi.Web.Data;
using AbonelikSistemi.Web.Models;
using Npgsql;

namespace AbonelikSistemi.Web.Repositories;

public sealed class PaketRepository(DbConnectionFactory db)
{
    public async Task<List<YayinPaket>> SearchAsync(
        string? arama = null,
        string? yayinTuru = null,
        string? periyot = null,
        bool sadeceAktif = false,
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT paket_id, paket_adi, yayin_turu, dagitim_periyodu,
                   abonelik_suresi_gun, ucret, aciklama, aktif_mi
            FROM yayin_paketleri
            WHERE (@arama = '' OR LOWER(paket_adi) LIKE @desen OR LOWER(COALESCE(aciklama, '')) LIKE @desen)
              AND (@tur = '' OR yayin_turu = @tur)
              AND (@periyot = '' OR dagitim_periyodu = @periyot)
              AND (@sadeceAktif = FALSE OR aktif_mi = TRUE)
            ORDER BY paket_id DESC;
            """;

        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.AddSearchFilter(arama);
        cmd.Parameters.AddWithValue("tur", yayinTuru?.Trim() ?? string.Empty);
        cmd.Parameters.AddWithValue("periyot", periyot?.Trim() ?? string.Empty);
        cmd.Parameters.AddWithValue("sadeceAktif", sadeceAktif);

        var list = new List<YayinPaket>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(MapPaket(reader));
        }
        return list;
    }

    public async Task<YayinPaket?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT paket_id, paket_adi, yayin_turu, dagitim_periyodu,
                   abonelik_suresi_gun, ucret, aciklama, aktif_mi
            FROM yayin_paketleri
            WHERE paket_id = @id;
            """;

        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", id);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? MapPaket(reader) : null;
    }

    public async Task<int> CreateAsync(string paketAdi, string yayinTuru, string periyot, int sureGun, decimal ucret, string? aciklama, bool aktifMi = true, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO yayin_paketleri (paket_adi, yayin_turu, dagitim_periyodu, abonelik_suresi_gun, ucret, aciklama, aktif_mi)
            VALUES (@paketAdi, @tur, @periyot, @sureGun, @ucret, @aciklama, @aktifMi)
            RETURNING paket_id;
            """;

        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("paketAdi", paketAdi.Trim());
        cmd.Parameters.AddWithValue("tur", yayinTuru.Trim());
        cmd.Parameters.AddWithValue("periyot", periyot.Trim());
        cmd.Parameters.AddWithValue("sureGun", sureGun);
        cmd.Parameters.AddWithValue("ucret", ucret);
        cmd.AddNullableVarchar("aciklama", aciklama);
        cmd.Parameters.AddWithValue("aktifMi", aktifMi);

        var id = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt32(id);
    }

    public async Task<bool> UpdateAsync(int paketId, string paketAdi, string yayinTuru, string periyot, int sureGun, decimal ucret, string? aciklama, bool aktifMi, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE yayin_paketleri
            SET paket_adi = @paketAdi,
                yayin_turu = @tur,
                dagitim_periyodu = @periyot,
                abonelik_suresi_gun = @sureGun,
                ucret = @ucret,
                aciklama = @aciklama,
                aktif_mi = @aktifMi
            WHERE paket_id = @id;
            """;

        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", paketId);
        cmd.Parameters.AddWithValue("paketAdi", paketAdi.Trim());
        cmd.Parameters.AddWithValue("tur", yayinTuru.Trim());
        cmd.Parameters.AddWithValue("periyot", periyot.Trim());
        cmd.Parameters.AddWithValue("sureGun", sureGun);
        cmd.Parameters.AddWithValue("ucret", ucret);
        cmd.AddNullableVarchar("aciklama", aciklama);
        cmd.Parameters.AddWithValue("aktifMi", aktifMi);

        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<bool> DeleteAsync(int paketId, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM yayin_paketleri WHERE paket_id = @id;";
        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", paketId);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    private static YayinPaket MapPaket(NpgsqlDataReader r) => new()
    {
        PaketId = r.GetInt32(0),
        PaketAdi = r.GetString(1),
        YayinTuru = r.GetString(2),
        DagitimPeriyodu = r.GetString(3),
        AbonelikSuresiGun = r.GetInt32(4),
        Ucret = r.GetDecimal(5),
        Aciklama = r.IsDBNull(6) ? null : r.GetString(6),
        AktifMi = r.GetBoolean(7)
    };
}
