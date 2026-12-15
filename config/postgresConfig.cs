// config/postgresConfig.cs
using Npgsql;

namespace DataEntryApp.config
{
    public sealed class PostgresConfig : IAsyncDisposable
    {
        private readonly NpgsqlDataSource _dataSource;

        public PostgresConfig(IConfiguration cfg)
        {
            var raw = cfg["POSTGRES_URI"]
                      ?? cfg.GetConnectionString("PostgresConnection")
                      ?? throw new InvalidOperationException("POSTGRES_URI missing from .env");

            if (raw.StartsWith("postgresql://") || raw.StartsWith("postgres://"))
            {
                var uri = new Uri(raw);
                var userInfo = uri.UserInfo.Split(':', 2);
                var b = new NpgsqlConnectionStringBuilder
                {
                    Host = uri.Host,
                    Port = uri.Port > 0 ? uri.Port : 5432,
                    Database = uri.AbsolutePath.TrimStart('/'),
                    Username = userInfo[0],
                    Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : "",
                    SslMode = SslMode.Disable,
                };
                _dataSource = NpgsqlDataSource.Create(b.ToString());
            }
            else
            {
                _dataSource = NpgsqlDataSource.Create(raw);
            }
        }

        public NpgsqlDataSource Get() => _dataSource;

        public ValueTask DisposeAsync() => _dataSource.DisposeAsync();
    }
}