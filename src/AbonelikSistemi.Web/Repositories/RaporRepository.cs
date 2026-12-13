using AbonelikSistemi.Web.Data;
using AbonelikSistemi.Web.Models;
using Npgsql;

namespace AbonelikSistemi.Web.Repositories;

public sealed class RaporRepository(DbConnectionFactory db)
{
    public async Task<SistemOzet> GetSistemOzetAsync()
    {
        const string sql = """
            SELECT
                (SELECT COUNT(*) FROM kullanicilar),
                (SELECT COUNT(*) FROM bolgeler),
                (SELECT COUNT(*) FROM yayin_paketleri WHERE aktif_mi = TRUE),
                (SELECT COUNT(*) FROM abonelikler WHERE durum = 'BEKLEMEDE'),
                (SELECT COUNT(*) FROM abonelikler WHERE durum = 'AKTIF'),
                (SELECT COUNT(*) FROM dagitim_kayitlari);
            """;

        await using var conn = await db.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return new SistemOzet();

        return new SistemOzet
        {
            ToplamKullanici = Convert.ToInt32(reader.GetInt64(0)),
            ToplamBolge = Convert.ToInt32(reader.GetInt64(1)),
            ToplamPaket = Convert.ToInt32(reader.GetInt64(2)),
            BekleyenTalepSayisi = Convert.ToInt32(reader.GetInt64(3)),
            AktifAbonelikSayisi = Convert.ToInt32(reader.GetInt64(4)),
            ToplamDagitimKaydi = Convert.ToInt32(reader.GetInt64(5))
        };
    }

    public async Task<List<Bolge>> GetBolgeDolulukRaporuAsync(string? sehirFilter = null)
    {
        const string sql = """
            SELECT bolge_id, bolge_adi, sehir, maks_kapasite, aktif_abone_sayisi
            FROM vw_bolge_doluluk_raporu
            WHERE (@sehir = '' OR LOWER(sehir) LIKE @desen OR LOWER(bolge_adi) LIKE @desen)
            ORDER BY doluluk_yuzdesi DESC, sehir, bolge_adi;
            """;

        var term = sehirFilter?.Trim().ToLowerInvariant() ?? string.Empty;
        await using var conn = await db.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("sehir", term);
        cmd.Parameters.AddWithValue("desen", $"%{term}%");

        var list = new List<Bolge>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new Bolge
            {
                BolgeId = reader.GetInt32(0),
                BolgeAdi = reader.GetString(1),
                Sehir = reader.GetString(2),
                MaksKapasite = reader.GetInt32(3),
                AktifAboneSayisi = reader.GetInt32(4)
            });
        }
        return list;
    }

    public async Task<List<PaketBolgeDagilimItem>> GetPaketBolgeDagilimRaporuAsync(string? arama = null)
    {
        const string sql = """
            SELECT bolge_id, sehir, bolge_adi, paket_id, paket_adi, yayin_turu, dagitim_periyodu,
                   aktif_adet, toplam_paket_tutari
            FROM vw_paket_bolge_dagilim_raporu
            WHERE (@arama = '' OR LOWER(sehir) LIKE @desen OR LOWER(bolge_adi) LIKE @desen OR LOWER(paket_adi) LIKE @desen)
            ORDER BY sehir, bolge_adi, aktif_adet DESC;
            """;

        var term = arama?.Trim().ToLowerInvariant() ?? string.Empty;
        await using var conn = await db.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("arama", term);
        cmd.Parameters.AddWithValue("desen", $"%{term}%");

        var list = new List<PaketBolgeDagilimItem>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new PaketBolgeDagilimItem
            {
                BolgeId = reader.GetInt32(0),
                Sehir = reader.GetString(1),
                BolgeAdi = reader.GetString(2),
                PaketId = reader.GetInt32(3),
                PaketAdi = reader.GetString(4),
                YayinTuru = reader.GetString(5),
                DagitimPeriyodu = reader.GetString(6),
                AktifAdet = Convert.ToInt32(reader.GetInt64(7)),
                ToplamPaketTutari = reader.GetDecimal(8)
            });
        }
        return list;
    }

    public async Task<List<AbonelikLog>> GetAbonelikLoglariAsync(int? abonelikId = null, string? islemTipi = null)
    {
        const string sql = """
            SELECT log_id, abonelik_id, islem_tipi, eski_durum, yeni_durum, log_zamani
            FROM abonelik_loglari
            WHERE (@abonelikId IS NULL OR abonelik_id = @abonelikId)
              AND (@tip = '' OR islem_tipi = @tip)
            ORDER BY log_zamani DESC, log_id DESC
            LIMIT 200;
            """;

        await using var conn = await db.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.AddNullableInt("abonelikId", abonelikId);
        cmd.Parameters.AddWithValue("tip", islemTipi?.Trim() ?? string.Empty);

        var list = new List<AbonelikLog>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new AbonelikLog
            {
                LogId = reader.GetInt32(0),
                AbonelikId = reader.GetInt32(1),
                IslemTipi = reader.GetString(2),
                EskiDurum = reader.IsDBNull(3) ? null : reader.GetString(3),
                YeniDurum = reader.IsDBNull(4) ? null : reader.GetString(4),
                LogZamani = reader.GetDateTime(5)
            });
        }
        return list;
    }
}
