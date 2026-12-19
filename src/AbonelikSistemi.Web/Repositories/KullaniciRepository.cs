using AbonelikSistemi.Web.Data;
using AbonelikSistemi.Web.Models;
using AbonelikSistemi.Web.Security;
using Npgsql;

namespace AbonelikSistemi.Web.Repositories;

public sealed class KullaniciRepository(DbConnectionFactory db)
{
    public async Task<Kullanici?> ValidateLoginAsync(string eposta, string sifre, CancellationToken ct = default)
    {
        const string sql = """
            SELECT k.kullanici_id, k.rol_id, r.rol_adi, k.ad, k.soyad, k.eposta,
                   k.sifre_hash, k.telefon, k.aktif_mi, k.kayit_tarihi
            FROM kullanicilar k
            JOIN roller r ON r.rol_id = k.rol_id
            WHERE LOWER(k.eposta) = LOWER(@eposta)
              AND k.aktif_mi = TRUE
            LIMIT 1;
            """;

        Kullanici? user;
        await using (var conn = await db.OpenConnectionAsync(ct))
        await using (var cmd = new NpgsqlCommand(sql, conn))
        {
            cmd.Parameters.AddWithValue("eposta", eposta.Trim());
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            user = await reader.ReadAsync(ct) ? MapKullanici(reader) : null;
        }

        if (user is null) return null;
        return PasswordService.VerifyPassword(sifre, user.SifreHash) ? user : null;
    }

    public async Task<List<Kullanici>> SearchAsync(
        string? arama = null,
        string? rolAdi = null,
        int? limit = null,
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT k.kullanici_id, k.rol_id, r.rol_adi, k.ad, k.soyad, k.eposta,
                   ''::text AS sifre_hash, k.telefon, k.aktif_mi, k.kayit_tarihi
            FROM kullanicilar k
            JOIN roller r ON r.rol_id = k.rol_id
            WHERE (@arama = '' OR LOWER(k.ad || ' ' || k.soyad) LIKE @desen OR LOWER(k.eposta) LIKE @desen)
              AND (@rol = '' OR r.rol_adi = @rol)
            ORDER BY k.kullanici_id DESC
            LIMIT @limit;
            """;

        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.AddSearchFilter(arama);
        cmd.Parameters.AddWithValue("rol", rolAdi?.Trim() ?? string.Empty);
        cmd.AddNullableInt("limit", limit);

        var list = new List<Kullanici>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(MapKullanici(reader));
        }
        return list;
    }

    public async Task<Kullanici?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT k.kullanici_id, k.rol_id, r.rol_adi, k.ad, k.soyad, k.eposta,
                   k.sifre_hash, k.telefon, k.aktif_mi, k.kayit_tarihi
            FROM kullanicilar k
            JOIN roller r ON r.rol_id = k.rol_id
            WHERE k.kullanici_id = @id;
            """;

        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", id);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? MapKullanici(reader) : null;
    }

    public async Task<List<Rol>> GetRollerAsync(CancellationToken ct = default)
    {
        const string sql = "SELECT rol_id, rol_adi, aciklama FROM roller ORDER BY rol_id;";
        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);

        var list = new List<Rol>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(new Rol
            {
                RolId = reader.GetInt32(0),
                RolAdi = reader.GetString(1),
                Aciklama = reader.IsDBNull(2) ? null : reader.GetString(2)
            });
        }
        return list;
    }

    public async Task<int> CreateAsync(int rolId, string ad, string soyad, string eposta, string plainPassword, string? telefon, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO kullanicilar (rol_id, ad, soyad, eposta, sifre_hash, telefon)
            VALUES (@rolId, @ad, @soyad, @eposta, @sifreHash, @telefon)
            RETURNING kullanici_id;
            """;

        var sifreHash = PasswordService.HashPassword(plainPassword);
        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("rolId", rolId);
        cmd.Parameters.AddWithValue("ad", ad.Trim());
        cmd.Parameters.AddWithValue("soyad", soyad.Trim());
        cmd.Parameters.AddWithValue("eposta", eposta.Trim().ToLowerInvariant());
        cmd.Parameters.AddWithValue("sifreHash", sifreHash);
        cmd.AddNullableVarchar("telefon", telefon);

        var id = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt32(id);
    }

    public async Task<Kullanici> RegisterAboneAsync(string ad, string soyad, string eposta, string plainPassword, string? telefon, CancellationToken ct = default)
    {
        const string sql = """
            WITH inserted AS (
                INSERT INTO kullanicilar (rol_id, ad, soyad, eposta, sifre_hash, telefon)
                SELECT rol_id, @ad, @soyad, @eposta, @sifreHash, @telefon
                FROM roller
                WHERE rol_adi = 'ABONE'
                LIMIT 1
                RETURNING kullanici_id, rol_id, ad, soyad, eposta, telefon, aktif_mi, kayit_tarihi
            )
            SELECT i.kullanici_id, i.rol_id, r.rol_adi, i.ad, i.soyad, i.eposta,
                   ''::text AS sifre_hash, i.telefon, i.aktif_mi, i.kayit_tarihi
            FROM inserted i
            JOIN roller r ON r.rol_id = i.rol_id;
            """;

        var sifreHash = PasswordService.HashPassword(plainPassword);
        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("ad", ad.Trim());
        cmd.Parameters.AddWithValue("soyad", soyad.Trim());
        cmd.Parameters.AddWithValue("eposta", eposta.Trim().ToLowerInvariant());
        cmd.Parameters.AddWithValue("sifreHash", sifreHash);
        cmd.AddNullableVarchar("telefon", telefon);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
        {
            throw new InvalidOperationException("Sistemde ABONE rolü tanımlı değil.");
        }

        return MapKullanici(reader);
    }

    public async Task<bool> UpdateAsync(int kullaniciId, int rolId, string ad, string soyad, string eposta, string? telefon, bool aktifMi, string? newPassword = null, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE kullanicilar
            SET rol_id = @rolId,
                ad = @ad,
                soyad = @soyad,
                eposta = @eposta,
                telefon = @telefon,
                aktif_mi = @aktifMi,
                sifre_hash = COALESCE(@yeniHash, sifre_hash)
            WHERE kullanici_id = @id;
            """;

        var yeniHash = string.IsNullOrWhiteSpace(newPassword)
            ? null
            : PasswordService.HashPassword(newPassword);

        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", kullaniciId);
        cmd.Parameters.AddWithValue("rolId", rolId);
        cmd.Parameters.AddWithValue("ad", ad.Trim());
        cmd.Parameters.AddWithValue("soyad", soyad.Trim());
        cmd.Parameters.AddWithValue("eposta", eposta.Trim().ToLowerInvariant());
        cmd.AddNullableVarchar("telefon", telefon);
        cmd.Parameters.AddWithValue("aktifMi", aktifMi);
        cmd.AddNullableVarchar("yeniHash", yeniHash);

        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<bool> DeleteAsync(int kullaniciId, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM kullanicilar WHERE kullanici_id = @id;";
        await using var conn = await db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", kullaniciId);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    private static Kullanici MapKullanici(NpgsqlDataReader r) => new()
    {
        KullaniciId = r.GetInt32(0),
        RolId = r.GetInt32(1),
        RolAdi = r.GetString(2),
        Ad = r.GetString(3),
        Soyad = r.GetString(4),
        Eposta = r.GetString(5),
        SifreHash = r.GetString(6),
        Telefon = r.IsDBNull(7) ? null : r.GetString(7),
        AktifMi = r.GetBoolean(8),
        KayitTarihi = r.GetDateTime(9)
    };
}
