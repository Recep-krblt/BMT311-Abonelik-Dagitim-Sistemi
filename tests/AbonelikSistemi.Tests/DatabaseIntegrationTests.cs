using AbonelikSistemi.Web.Data;
using AbonelikSistemi.Web.Repositories;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace AbonelikSistemi.Tests;

[Collection("LiveDb")]
public class DatabaseIntegrationTests
{
    private static string? GetTestConnectionString()
        => Environment.GetEnvironmentVariable("BMT311_TEST_DB");

    private static DbConnectionFactory CreateFactory(string connStr)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = connStr
            })
            .Build();
        return new DbConnectionFactory(config);
    }

    private static async Task ResetDatabaseAsync(DbConnectionFactory factory)
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "db"));
        var files = new[] { "01_schema.sql", "02_procedures_triggers.sql", "03_views.sql", "04_seed.sql" };

        await using var conn = await factory.OpenConnectionAsync();
        foreach (var file in files)
        {
            var sql = await File.ReadAllTextAsync(Path.Combine(root, file));
            await using var cmd = new NpgsqlCommand(sql, conn);
            await cmd.ExecuteNonQueryAsync();
        }
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task LivePostgres_SchemaProceduresTriggersAndCrud_WorkEndToEnd()
    {
        var connStr = GetTestConnectionString();
        if (string.IsNullOrWhiteSpace(connStr))
        {
            // BMT311_TEST_DB ortam değişkeni ayarlandığında canlı PostgreSQL üzerinde çalışır.
            return;
        }

        await using var factory = CreateFactory(connStr);
        await ResetDatabaseAsync(factory);

        var kullaniciRepo = new KullaniciRepository(factory);
        var abonelikRepo = new AbonelikRepository(factory);
        var bolgeRepo = new BolgeRepository(factory);
        var adresRepo = new AdresRepository(factory);
        var raporRepo = new RaporRepository(factory);
        var dagitimRepo = new DagitimRepository(factory);
        var paketRepo = new PaketRepository(factory);

        // 1. Login & BCrypt şifre kontrolü
        var yonetici = await kullaniciRepo.ValidateLoginAsync("yonetici@dagitim.local", "Yonetici123!");
        Assert.NotNull(yonetici);
        Assert.Equal("YONETICI", yonetici.RolAdi);
        Assert.Null(await kullaniciRepo.ValidateLoginAsync("yonetici@dagitim.local", "YanlisSifre"));

        // 2. Yetkisiz rol (ABONE) onay veremez
        var unauthEx = await Assert.ThrowsAsync<PostgresException>(() =>
            abonelikRepo.OnaylaVeyaReddetAsync(2, 2, true));
        Assert.Contains("Yetkisiz işlem", unauthEx.MessageText);

        // 3. Kapasite sınırı (Çankaya kapasite = 2; seed'de 1 aktif var -> 2. onaylanır, 3. reddedilir)
        await abonelikRepo.OnaylaVeyaReddetAsync(2, yonetici.KullaniciId, true);
        var cankaya = await bolgeRepo.GetByIdAsync(1);
        Assert.NotNull(cankaya);
        Assert.Equal(2, cankaya.AktifAboneSayisi);

        // Yeni abone adresi Çankaya'ya ekle ve talep aç, onay kapasite dolu hatası vermeli
        var yeniAdresId = await adresRepo.CreateAsync(4, 1, "Ofis", "Kızılay Meydan No:5", "06420", false);
        await abonelikRepo.TalepOlusturAsync(4, yeniAdresId, 1);
        var talepler = await abonelikRepo.SearchDetayAsync(durum: "BEKLEMEDE", bolgeId: 1);
        var sonTalep = Assert.Single(talepler);

        var capEx = await Assert.ThrowsAsync<PostgresException>(() =>
            abonelikRepo.OnaylaVeyaReddetAsync(sonTalep.AbonelikId, yonetici.KullaniciId, true));
        Assert.Contains("kapasitesi dolu", capEx.MessageText);

        // 4. İptal & Trigger sayacı + log doğrulaması
        await abonelikRepo.IptalEtAsync(2, 3);
        cankaya = await bolgeRepo.GetByIdAsync(1);
        Assert.Equal(1, cankaya!.AktifAboneSayisi);

        var loglar = await raporRepo.GetAbonelikLoglariAsync(abonelikId: 2);
        Assert.Contains(loglar, l => l.IslemTipi == "UPDATE" && l.EskiDurum == "AKTIF" && l.YeniDurum == "IPTAL");

        // 5. Adres bölgesi değişiminde trg_adres_bolge_koruma sayaçları senkronize etmeli
        var kadikoyOnce = await bolgeRepo.GetByIdAsync(2);
        var niluferOnce = await bolgeRepo.GetByIdAsync(3);
        Assert.NotNull(kadikoyOnce);
        Assert.NotNull(niluferOnce);
        await adresRepo.UpdateAsync(3, 4, 3, "Ev", "Özlüce Bulvarı", "16120", true);
        var kadikoySonra = await bolgeRepo.GetByIdAsync(2);
        var niluferSonra = await bolgeRepo.GetByIdAsync(3);
        Assert.Equal(kadikoyOnce.AktifAboneSayisi - 1, kadikoySonra!.AktifAboneSayisi);
        Assert.Equal(niluferOnce.AktifAboneSayisi + 1, niluferSonra!.AktifAboneSayisi);

        // 6. Rapor görünümleri, arama ve dağıtım CRUD doğrulaması
        var ozet = await raporRepo.GetSistemOzetAsync();
        Assert.True(ozet.AktifAbonelikSayisi >= 2);
        Assert.NotEmpty(await raporRepo.GetBolgeDolulukRaporuAsync("Ankara"));
        Assert.NotEmpty(await raporRepo.GetPaketBolgeDagilimRaporuAsync());
        Assert.NotEmpty(await paketRepo.SearchAsync(arama: "Gazete", yayinTuru: "GAZETE"));
        var dagitimId = await dagitimRepo.CreateAsync(1, DateOnly.FromDateTime(DateTime.Today), "HAZIRLANIYOR", "Test kurye");
        var yeniTarih = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        await dagitimRepo.UpdateStatusAsync(dagitimId, "TESLIM_EDILDI", "Teslim edildi", dagitimTarihi: yeniTarih);
        var updatedDagitim = (await dagitimRepo.SearchAsync(aboneId: 2)).First(d => d.DagitimId == dagitimId);
        Assert.Equal(yeniTarih, updatedDagitim.DagitimTarihi);
        await dagitimRepo.DeleteAsync(dagitimId);
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task LivePostgres_HardeningConstraints_ConcurrencyLocks_AndSinglePoolRegistration_Work()
    {
        var connStr = GetTestConnectionString();
        if (string.IsNullOrWhiteSpace(connStr))
        {
            return;
        }

        await using var factory = CreateFactory(connStr);
        await ResetDatabaseAsync(factory);

        var kullaniciRepo = new KullaniciRepository(factory);
        var abonelikRepo = new AbonelikRepository(factory);
        var bolgeRepo = new BolgeRepository(factory);
        var adresRepo = new AdresRepository(factory);

        // 1. Mixed-case duplicate email triggers 23505 (uq_kullanicilar_eposta_lower)
        var dupEx = await Assert.ThrowsAsync<PostgresException>(() =>
            kullaniciRepo.CreateAsync(2, "Test", "User", "AYSE@ORNEK.COM", "Abone123!", null));
        Assert.Equal("23505", dupEx.SqlState);

        // 2. Whitespace-only bolge_adi triggers 23514 (chk_bolgeler_bolge_adi)
        var blankEx = await Assert.ThrowsAsync<PostgresException>(() =>
            bolgeRepo.CreateAsync("   ", "Ankara", 5));
        Assert.Equal("23514", blankEx.SqlState);

        // 3. Concurrent approval race for the last slot in Çankaya (capacity = 2, currently 1 active)
        var yeniAdres = await adresRepo.CreateAsync(4, 1, "Çankaya Ek", "Cinnah Cad. No:10", "06690", false);
        await abonelikRepo.TalepOlusturAsync(4, yeniAdres, 1);
        var bekleyenler = await abonelikRepo.SearchDetayAsync(durum: "BEKLEMEDE", bolgeId: 1);
        Assert.Equal(2, bekleyenler.Count);

        var raceTasks = bekleyenler.Select(async item =>
        {
            try
            {
                await abonelikRepo.OnaylaVeyaReddetAsync(item.AbonelikId, 1, true);
                return "OK";
            }
            catch (PostgresException ex) when (ex.SqlState == "P0001")
            {
                return "CAPACITY_FULL";
            }
        });
        var outcomes = await Task.WhenAll(raceTasks);
        Assert.Equal(1, outcomes.Count(x => x == "OK"));
        Assert.Equal(1, outcomes.Count(x => x == "CAPACITY_FULL"));
        var cankaya = await bolgeRepo.GetByIdAsync(1);
        Assert.Equal(2, cankaya!.AktifAboneSayisi);

        // 4. RegisterAboneAsync works with Max Pool Size=1 (no nested connections held)
        var singlePoolConnStr = new NpgsqlConnectionStringBuilder(connStr) { MaxPoolSize = 1 }.ConnectionString;
        await using var singlePoolFactory = CreateFactory(singlePoolConnStr);
        var singlePoolRepo = new KullaniciRepository(singlePoolFactory);
        var registered = await singlePoolRepo.RegisterAboneAsync("Tekil", "Havuz", $"tekil.{Guid.NewGuid():N}@ornek.com", "Abone123!", null);
        Assert.Equal("ABONE", registered.RolAdi);

        // 5. sp_suresi_dolanlari_guncelle runs concurrently with sp_abonelik_iptal and region move without 40P01 deadlock
        await using (var conn = await factory.OpenConnectionAsync())
        await using (var cmd = new NpgsqlCommand("UPDATE abonelikler SET baslangic_tarihi = CURRENT_DATE - 31, bitis_tarihi = CURRENT_DATE - 1 WHERE abonelik_id IN (1, 3);", conn))
        {
            await cmd.ExecuteNonQueryAsync();
        }
        var cancelExpiredTask = async () =>
        {
            try { await abonelikRepo.IptalEtAsync(3, 4); }
            catch (PostgresException ex) when (ex.SqlState == "P0001") { /* SURESI_DOLDU yarışı kazanırsa beklenen iş kuralı */ }
        };
        await Task.WhenAll(
            abonelikRepo.SuresiDolanlariGuncelleAsync(),
            cancelExpiredTask(),
            adresRepo.UpdateAsync(5, 6, 4, "Ev", "Özlüce Bulvarı", "16120", true)
        );

        // 6. >50 expired AKTIF rows in the same region (SPI cursor boundary check) raced with sp_abonelik_iptal on row 55
        int lastExpiredId = 0;
        await using (var conn = await factory.OpenConnectionAsync())
        {
            await using var capCmd = new NpgsqlCommand("UPDATE bolgeler SET maks_kapasite = 100 WHERE bolge_id = (SELECT bolge_id FROM adresler WHERE adres_id = 5);", conn);
            await capCmd.ExecuteNonQueryAsync();

            for (int i = 0; i < 55; i++)
            {
                await using var pCmd = new NpgsqlCommand(
                    "INSERT INTO yayin_paketleri (paket_adi, yayin_turu, dagitim_periyodu, abonelik_suresi_gun, ucret) VALUES (@n, 'DERGI', 'AYLIK', 30, 10) RETURNING paket_id;", conn);
                pCmd.Parameters.AddWithValue("n", $"BatchPkg_{i}_{Guid.NewGuid():N}"[..30]);
                var pid = Convert.ToInt32(await pCmd.ExecuteScalarAsync());

                await using var aCmd = new NpgsqlCommand(
                    "INSERT INTO abonelikler (adres_id, paket_id, onaylayan_id, durum, baslangic_tarihi, bitis_tarihi) VALUES (5, @pid, 1, 'AKTIF', CURRENT_DATE - 31, CURRENT_DATE - 1) RETURNING abonelik_id;", conn);
                aCmd.Parameters.AddWithValue("pid", pid);
                lastExpiredId = Convert.ToInt32(await aCmd.ExecuteScalarAsync());
            }
        }

        var cancelRow55 = async () =>
        {
            try { await abonelikRepo.IptalEtAsync(lastExpiredId, 6); }
            catch (PostgresException ex) when (ex.SqlState == "P0001") { /* SURESI_DOLDU önce kapattıysa beklenen */ }
        };
        await Task.WhenAll(abonelikRepo.SuresiDolanlariGuncelleAsync(), cancelRow55());
    }
}
