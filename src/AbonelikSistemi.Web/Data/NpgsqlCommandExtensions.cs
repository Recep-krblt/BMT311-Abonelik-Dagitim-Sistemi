using Npgsql;
using NpgsqlTypes;

namespace AbonelikSistemi.Web.Data;

public static class NpgsqlCommandExtensions
{
    public static void AddNullableInt(this NpgsqlCommand cmd, string name, int? value)
    {
        var p = cmd.Parameters.Add(name, NpgsqlDbType.Integer);
        p.Value = value.HasValue ? value.Value : DBNull.Value;
    }

    public static void AddNullableVarchar(this NpgsqlCommand cmd, string name, string? value)
    {
        var p = cmd.Parameters.Add(name, NpgsqlDbType.Varchar);
        p.Value = string.IsNullOrWhiteSpace(value) ? DBNull.Value : value.Trim();
    }

    public static void AddSearchFilter(
        this NpgsqlCommand cmd,
        string? arama,
        string termParamName = "arama",
        string patternParamName = "desen")
    {
        var term = arama?.Trim().ToLowerInvariant() ?? string.Empty;
        cmd.Parameters.AddWithValue(termParamName, term);
        cmd.Parameters.AddWithValue(patternParamName, $"%{term}%");
    }
}
