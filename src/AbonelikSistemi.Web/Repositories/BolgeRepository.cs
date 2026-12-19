using AbonelikSistemi.Web.Data;
using AbonelikSistemi.Web.Models;
using Npgsql;

namespace AbonelikSistemi.Web.Repositories;

public sealed class BolgeRepository(DbConnectionFactory db)
{
    public async Task<List<Bolge>> SearchAsync(string? arama = null, CancellationToken ct = default)
    {
        const string sql = """
            SELECT bolge_id, bolge_adi, sehir, maks_kapasite, aktif_abone_sayisi
            FROM bolgeler
            WHERE (@arama = '' OR LOWER(bolge_adi) LIKE @desen OR LOWER(sehir) LIKE @desen)
            ORDER BY sehir, bolge_adi;
            """;

        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.AddSearchFilter(arama);

        var list = new List<Bolge>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(MapBolge(reader));
        }
        return list;
    }

    public async Task<Bolge?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT bolge_id, bolge_adi, sehir, maks_kapasite, aktif_abone_sayisi
            FROM bolgeler
            WHERE bolge_id = @id;
            """;

        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", id);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? MapBolge(reader) : null;
    }

    public async Task<int> CreateAsync(string bolgeAdi, string sehir, int maksKapasite, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO bolgeler (bolge_adi, sehir, maks_kapasite)
            VALUES (@bolgeAdi, @sehir, @maksKapasite)
            RETURNING bolge_id;
            """;

        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("bolgeAdi", bolgeAdi.Trim());
        cmd.Parameters.AddWithValue("sehir", sehir.Trim());
        cmd.Parameters.AddWithValue("maksKapasite", maksKapasite);

        var id = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt32(id);
    }

    public async Task<bool> UpdateAsync(int bolgeId, string bolgeAdi, string sehir, int maksKapasite, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE bolgeler
            SET bolge_adi = @bolgeAdi,
                sehir = @sehir,
                maks_kapasite = @maksKapasite
            WHERE bolge_id = @id;
            """;

        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", bolgeId);
        cmd.Parameters.AddWithValue("bolgeAdi", bolgeAdi.Trim());
        cmd.Parameters.AddWithValue("sehir", sehir.Trim());
        cmd.Parameters.AddWithValue("maksKapasite", maksKapasite);

        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<bool> DeleteAsync(int bolgeId, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM bolgeler WHERE bolge_id = @id;";
        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", bolgeId);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    private static Bolge MapBolge(NpgsqlDataReader r) => new()
    {
        BolgeId = r.GetInt32(0),
        BolgeAdi = r.GetString(1),
        Sehir = r.GetString(2),
        MaksKapasite = r.GetInt32(3),
        AktifAboneSayisi = r.GetInt32(4)
    };
}
