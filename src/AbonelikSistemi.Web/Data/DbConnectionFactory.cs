using Npgsql;

namespace AbonelikSistemi.Web.Data;

public sealed class DbConnectionFactory : IAsyncDisposable
{
    private readonly NpgsqlDataSource _dataSource;

    public DbConnectionFactory(IConfiguration configuration)
    {
        var connStr = Environment.GetEnvironmentVariable("BMT311_DB_CONNECTION")
                      ?? configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connStr))
        {
            throw new InvalidOperationException(
                "PostgreSQL bağlantı dizesi bulunamadı. 'BMT311_DB_CONNECTION' ortam değişkenini veya appsettings.Development.json içindeki 'ConnectionStrings:DefaultConnection' değerini ayarlayın.");
        }

        _dataSource = NpgsqlDataSource.Create(connStr);
    }

    public async Task<NpgsqlConnection> OpenConnectionAsync(CancellationToken ct = default)
        => await _dataSource.OpenConnectionAsync(ct);

    public ValueTask DisposeAsync() => _dataSource.DisposeAsync();
}
