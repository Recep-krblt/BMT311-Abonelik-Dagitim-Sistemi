using AbonelikSistemi.Web.Data;
using AbonelikSistemi.Web.Models;
using Npgsql;

namespace AbonelikSistemi.Web.Repositories;

public sealed class DagitimRepository(DbConnectionFactory db)
{
    public async Task<List<DagitimKaydi>> SearchAsync(
        string? arama = null,
        string? teslimDurumu = null,
        int? aboneId = null,
        int? limit = null,
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT d.dagitim_id, d.abonelik_id,
                   k.ad || ' ' || k.soyad AS abone_ad,
                   yp.paket_adi,
                   b.sehir || ' / ' || b.bolge_adi AS bolge_tam,
                   a.acik_adres,
                   d.dagitim_tarihi,
                   d.teslim_durumu,
                   d.notlar
            FROM dagitim_kayitlari d
            JOIN abonelikler ab ON ab.abonelik_id = d.abonelik_id
            JOIN adresler a ON a.adres_id = ab.adres_id
            JOIN kullanicilar k ON k.kullanici_id = a.kullanici_id
            JOIN bolgeler b ON b.bolge_id = a.bolge_id
            JOIN yayin_paketleri yp ON yp.paket_id = ab.paket_id
            WHERE (@aboneId IS NULL OR a.kullanici_id = @aboneId)
              AND (@durum = '' OR d.teslim_durumu = @durum)
              AND (@arama = '' OR LOWER(k.ad || ' ' || k.soyad) LIKE @desen
                   OR LOWER(yp.paket_adi) LIKE @desen
                   OR LOWER(b.bolge_adi) LIKE @desen
                   OR LOWER(b.sehir) LIKE @desen)
            ORDER BY d.dagitim_tarihi DESC, d.dagitim_id DESC
            LIMIT @limit;
            """;

        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.AddNullableInt("aboneId", aboneId);
        cmd.Parameters.AddWithValue("durum", teslimDurumu?.Trim() ?? string.Empty);
        cmd.AddSearchFilter(arama);
        cmd.AddNullableInt("limit", limit);

        var list = new List<DagitimKaydi>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(new DagitimKaydi
            {
                DagitimId = reader.GetInt32(0),
                AbonelikId = reader.GetInt32(1),
                AboneAdSoyad = reader.GetString(2),
                PaketAdi = reader.GetString(3),
                BolgeTamAd = reader.GetString(4),
                AcikAdres = reader.GetString(5),
                DagitimTarihi = reader.GetFieldValue<DateOnly>(6),
                TeslimDurumu = reader.GetString(7),
                Notlar = reader.IsDBNull(8) ? null : reader.GetString(8)
            });
        }
        return list;
    }

    public async Task<int> CreateAsync(int abonelikId, DateOnly dagitimTarihi, string teslimDurumu, string? notlar, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO dagitim_kayitlari (abonelik_id, dagitim_tarihi, teslim_durumu, notlar)
            VALUES (@abonelikId, @tarih, @durum, @notlar)
            RETURNING dagitim_id;
            """;

        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("abonelikId", abonelikId);
        cmd.Parameters.AddWithValue("tarih", dagitimTarihi);
        cmd.Parameters.AddWithValue("durum", teslimDurumu.Trim());
        cmd.AddNullableVarchar("notlar", notlar);

        var id = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt32(id);
    }

    public async Task<bool> UpdateStatusAsync(int dagitimId, string teslimDurumu, string? notlar, CancellationToken ct = default, DateOnly? dagitimTarihi = null)
    {
        const string sql = """
            UPDATE dagitim_kayitlari
            SET dagitim_tarihi = COALESCE(@tarih, dagitim_tarihi),
                teslim_durumu = @durum,
                notlar = @notlar
            WHERE dagitim_id = @id;
            """;

        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", dagitimId);
        var pTarih = cmd.Parameters.Add("tarih", NpgsqlTypes.NpgsqlDbType.Date);
        pTarih.Value = dagitimTarihi.HasValue ? dagitimTarihi.Value : DBNull.Value;
        cmd.Parameters.AddWithValue("durum", teslimDurumu.Trim());
        cmd.AddNullableVarchar("notlar", notlar);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<bool> DeleteAsync(int dagitimId, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM dagitim_kayitlari WHERE dagitim_id = @id;";
        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", dagitimId);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }
}
