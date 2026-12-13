using AbonelikSistemi.Web.Data;
using AbonelikSistemi.Web.Models;
using AbonelikSistemi.Web.Security;
using Npgsql;

namespace AbonelikSistemi.Tests;

public class UnitTests
{
    [Fact]
    public void HashPassword_CreatesBcryptHash_AndVerifySucceeds()
    {
        var hash = PasswordService.HashPassword("GucluSifre123!");

        Assert.StartsWith("$2", hash);
        Assert.True(PasswordService.VerifyPassword("GucluSifre123!", hash));
        Assert.False(PasswordService.VerifyPassword("YanlisSifre", hash));
    }

    [Theory]
    [InlineData(null, "$2a$12$abcdefghijklmnopqrstuuabcdefghijklmnopqrstuuabcdefghij")]
    [InlineData("", "$2a$12$abcdefghijklmnopqrstuuabcdefghijklmnopqrstuuabcdefghij")]
    [InlineData("Sifre123", null)]
    [InlineData("Sifre123", "")]
    [InlineData("Sifre123", "bozuk_hash_degeri")]
    public void VerifyPassword_InvalidOrNullInputs_ReturnsFalseWithoutThrowing(string? plain, string? hash)
    {
        var result = PasswordService.VerifyPassword(plain, hash);
        Assert.False(result);
    }

    [Fact]
    public void HashPassword_EmptyInput_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => PasswordService.HashPassword("   "));
    }

    [Fact]
    public void Bolge_Calculations_AreAccurate()
    {
        var bolge = new Bolge { MaksKapasite = 4, AktifAboneSayisi = 3 };
        Assert.Equal(1, bolge.KalanKapasite);
        Assert.Equal(75.0m, bolge.DolulukYuzdesi);
    }

    [Fact]
    public void PostgresErrorMapper_MapsSqlStatesAndRaiseException()
    {
        var p0001 = new PostgresException("Çankaya Merkez bölgesi dağıtım kapasitesi dolu (2 / 2).", "ERROR", "ERROR", "P0001");
        Assert.Contains("kapasitesi dolu", PostgresErrorMapper.ToUserMessage(p0001));

        var fkEx = new PostgresException("fk violation", "ERROR", "ERROR", "23503");
        Assert.Contains("bağlı kayıt", PostgresErrorMapper.ToUserMessage(fkEx), StringComparison.OrdinalIgnoreCase);

        var uniqEx = new PostgresException("unique violation", "ERROR", "ERROR", "23505");
        Assert.Contains("zaten mevcut", PostgresErrorMapper.ToUserMessage(uniqEx), StringComparison.OrdinalIgnoreCase);
    }
}
