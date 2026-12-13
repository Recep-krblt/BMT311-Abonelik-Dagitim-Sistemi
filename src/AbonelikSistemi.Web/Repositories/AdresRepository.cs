using AbonelikSistemi.Web.Data;
using AbonelikSistemi.Web.Models;
using Npgsql;

namespace AbonelikSistemi.Web.Repositories;

public sealed class AdresRepository(DbConnectionFactory db)
{
    public async Task<List<Adres>> SearchAsync(int? kullaniciId = null, string? arama = null, CancellationToken ct = default)
    {
        const string sql = """
            SELECT a.adres_id, a.kullanici_id, k.ad || ' ' || k.soyad AS kullanici_ad,
                   a.bolge_id, b.sehir, b.bolge_adi, a.adres_basligi, a.acik_adres,
                   a.posta_kodu, a.varsayilan_mi
            FROM adresler a
            JOIN kullanicilar k ON k.kullanici_id = a.kullanici_id
            JOIN bolgeler b ON b.bolge_id = a.bolge_id
            WHERE (@kullaniciId IS NULL OR a.kullanici_id = @kullaniciId)
              AND (@arama = '' OR LOWER(a.adres_basligi) LIKE @desen
                   OR LOWER(a.acik_adres) LIKE @desen
                   OR LOWER(b.bolge_adi) LIKE @desen
                   OR LOWER(b.sehir) LIKE @desen
                   OR LOWER(k.ad || ' ' || k.soyad) LIKE @desen)
            ORDER BY a.varsayilan_mi DESC, a.adres_id DESC;
            """;

        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.AddNullableInt("kullaniciId", kullaniciId);
        cmd.AddSearchFilter(arama);

        var list = new List<Adres>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(MapAdres(reader));
        }
        return list;
    }

    public async Task<Adres?> GetByIdAsync(int adresId, int? ownerKullaniciId = null, CancellationToken ct = default)
    {
        const string sql = """
            SELECT a.adres_id, a.kullanici_id, k.ad || ' ' || k.soyad AS kullanici_ad,
                   a.bolge_id, b.sehir, b.bolge_adi, a.adres_basligi, a.acik_adres,
                   a.posta_kodu, a.varsayilan_mi
            FROM adresler a
            JOIN kullanicilar k ON k.kullanici_id = a.kullanici_id
            JOIN bolgeler b ON b.bolge_id = a.bolge_id
            WHERE a.adres_id = @id
              AND (@ownerId IS NULL OR a.kullanici_id = @ownerId);
            """;

        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", adresId);
        cmd.AddNullableInt("ownerId", ownerKullaniciId);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? MapAdres(reader) : null;
    }

    public async Task<int> CreateAsync(int kullaniciId, int bolgeId, string adresBasligi, string acikAdres, string? postaKodu, bool varsayilanMi, CancellationToken ct = default)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        if (varsayilanMi)
        {
            const string clearSql = "UPDATE adresler SET varsayilan_mi = FALSE WHERE kullanici_id = @uid AND varsayilan_mi = TRUE;";
            await using var clearCmd = new NpgsqlCommand(clearSql, conn, tx);
            clearCmd.Parameters.AddWithValue("uid", kullaniciId);
            await clearCmd.ExecuteNonQueryAsync(ct);
        }

        const string insertSql = """
            INSERT INTO adresler (kullanici_id, bolge_id, adres_basligi, acik_adres, posta_kodu, varsayilan_mi)
            VALUES (@uid, @bolgeId, @baslik, @acikAdres, @postaKodu, @varsayilan)
            RETURNING adres_id;
            """;
        await using var cmd = new NpgsqlCommand(insertSql, conn, tx);
        cmd.Parameters.AddWithValue("uid", kullaniciId);
        cmd.Parameters.AddWithValue("bolgeId", bolgeId);
        cmd.Parameters.AddWithValue("baslik", adresBasligi.Trim());
        cmd.Parameters.AddWithValue("acikAdres", acikAdres.Trim());
        cmd.AddNullableVarchar("postaKodu", postaKodu);
        cmd.Parameters.AddWithValue("varsayilan", varsayilanMi);

        var id = await cmd.ExecuteScalarAsync(ct);
        await tx.CommitAsync(ct);
        return Convert.ToInt32(id);
    }

    public async Task<bool> UpdateAsync(int adresId, int? ownerKullaniciId, int bolgeId, string adresBasligi, string acikAdres, string? postaKodu, bool varsayilanMi, CancellationToken ct = default)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        const string ownerSql = "SELECT kullanici_id FROM adresler WHERE adres_id = @id FOR UPDATE;";
        await using var ownerCmd = new NpgsqlCommand(ownerSql, conn, tx);
        ownerCmd.Parameters.AddWithValue("id", adresId);
        var ownerObj = await ownerCmd.ExecuteScalarAsync(ct);
        if (ownerObj is null) return false;

        var actualOwnerId = Convert.ToInt32(ownerObj);
        if (ownerKullaniciId.HasValue && actualOwnerId != ownerKullaniciId.Value)
        {
            return false;
        }

        if (varsayilanMi)
        {
            const string clearSql = "UPDATE adresler SET varsayilan_mi = FALSE WHERE kullanici_id = @uid AND adres_id <> @id AND varsayilan_mi = TRUE;";
            await using var clearCmd = new NpgsqlCommand(clearSql, conn, tx);
            clearCmd.Parameters.AddWithValue("uid", actualOwnerId);
            clearCmd.Parameters.AddWithValue("id", adresId);
            await clearCmd.ExecuteNonQueryAsync(ct);
        }

        const string updateSql = """
            UPDATE adresler
            SET bolge_id = @bolgeId,
                adres_basligi = @baslik,
                acik_adres = @acikAdres,
                posta_kodu = @postaKodu,
                varsayilan_mi = @varsayilan
            WHERE adres_id = @id;
            """;
        await using var cmd = new NpgsqlCommand(updateSql, conn, tx);
        cmd.Parameters.AddWithValue("id", adresId);
        cmd.Parameters.AddWithValue("bolgeId", bolgeId);
        cmd.Parameters.AddWithValue("baslik", adresBasligi.Trim());
        cmd.Parameters.AddWithValue("acikAdres", acikAdres.Trim());
        cmd.AddNullableVarchar("postaKodu", postaKodu);
        cmd.Parameters.AddWithValue("varsayilan", varsayilanMi);

        await cmd.ExecuteNonQueryAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> DeleteAsync(int adresId, int? ownerKullaniciId = null, CancellationToken ct = default)
    {
        const string sql = """
            DELETE FROM adresler
            WHERE adres_id = @id
              AND (@ownerId IS NULL OR kullanici_id = @ownerId);
            """;

        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", adresId);
        cmd.AddNullableInt("ownerId", ownerKullaniciId);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    private static Adres MapAdres(NpgsqlDataReader r) => new()
    {
        AdresId = r.GetInt32(0),
        KullaniciId = r.GetInt32(1),
        KullaniciAdSoyad = r.GetString(2),
        BolgeId = r.GetInt32(3),
        Sehir = r.GetString(4),
        BolgeAdi = r.GetString(5),
        AdresBasligi = r.GetString(6),
        AcikAdres = r.GetString(7),
        PostaKodu = r.IsDBNull(8) ? null : r.GetString(8),
        VarsayilanMi = r.GetBoolean(9)
    };
}
