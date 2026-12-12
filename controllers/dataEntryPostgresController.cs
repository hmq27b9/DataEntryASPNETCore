using DataEntryApp.models;
using Npgsql;
using NpgsqlTypes;

namespace DataEntryApp.controllers
{
    public static class dataEntryPostgresController
    {
        public record entryDto(string? fieldA, string? fieldB, string? fieldC);

        public static async Task<IResult> list(IConfiguration cfg)
        {
            var entries = new List<dataEntryPostgres>();
            await using var c = new NpgsqlConnection(getConn(cfg));
            await c.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                "SELECT id, field_a, field_b, field_c, created_at, updated_at " +
                "FROM data_entry_postgres ORDER BY created_at DESC", c);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
                entries.Add(mapRow(r));
            return Results.Ok(new { entries });
        }

        public static async Task<IResult> create(entryDto dto, IConfiguration cfg)
        {
            if (string.IsNullOrWhiteSpace(dto.fieldA) || string.IsNullOrWhiteSpace(dto.fieldB))
                return Results.BadRequest(new { error = "field_a and field_b are required" });

            var entry = new dataEntryPostgres
            {
                id = Guid.NewGuid(),
                fieldA = dto.fieldA,
                fieldB = dto.fieldB,
                fieldC = dto.fieldC,
                createdAt = DateTime.UtcNow,
                updatedAt = DateTime.UtcNow,
            };

            await using var c = new NpgsqlConnection(getConn(cfg));
            await c.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                "INSERT INTO data_entry_postgres (id, field_a, field_b, field_c) " +
                "VALUES (@id, @a, @b, @c)", c);
            cmd.Parameters.Add(new NpgsqlParameter("id", NpgsqlDbType.Uuid) { Value = entry.id });
            cmd.Parameters.AddWithValue("a", entry.fieldA);
            cmd.Parameters.AddWithValue("b", entry.fieldB);
            cmd.Parameters.AddWithValue("c", (object?)entry.fieldC ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync();

            return Results.Created($"/api/data-entry-postgres/{entry.id}", new { entry });
        }

        public static async Task<IResult> update(Guid id, entryDto dto, IConfiguration cfg)
        {
            if (string.IsNullOrWhiteSpace(dto.fieldA) || string.IsNullOrWhiteSpace(dto.fieldB))
                return Results.BadRequest(new { error = "field_a and field_b are required" });

            await using var c = new NpgsqlConnection(getConn(cfg));
            await c.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                @"UPDATE data_entry_postgres
                  SET field_a=@a, field_b=@b, field_c=@c, updated_at=NOW()
                  WHERE id=@id
                  RETURNING id, field_a, field_b, field_c, created_at, updated_at", c);
            cmd.Parameters.Add(new NpgsqlParameter("id", NpgsqlDbType.Uuid) { Value = id });
            cmd.Parameters.AddWithValue("a", dto.fieldA);
            cmd.Parameters.AddWithValue("b", dto.fieldB);
            cmd.Parameters.AddWithValue("c", (object?)dto.fieldC ?? DBNull.Value);

            await using var r = await cmd.ExecuteReaderAsync();
            if (!await r.ReadAsync())
                return Results.NotFound(new { error = "Entry not found" });

            return Results.Ok(new { entry = mapRow(r) });
        }

        public static async Task<IResult> remove(Guid id, IConfiguration cfg)
        {
            await using var c = new NpgsqlConnection(getConn(cfg));
            await c.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                "DELETE FROM data_entry_postgres WHERE id=@id", c);
            cmd.Parameters.Add(new NpgsqlParameter("id", NpgsqlDbType.Uuid) { Value = id });
            await cmd.ExecuteNonQueryAsync();
            return Results.NoContent();
        }

        private static string getConn(IConfiguration cfg)
        {
            var raw = cfg.GetConnectionString("PostgresConnection")
                      ?? cfg["DATABASE_URL"]
                      ?? throw new InvalidOperationException("No Postgres connection configured");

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
                return b.ToString();
            }

            return raw;
        }

        private static dataEntryPostgres mapRow(NpgsqlDataReader r) => new()
        {
            id = r.GetGuid(0),
            fieldA = r.GetString(1),
            fieldB = r.GetString(2),
            fieldC = r.IsDBNull(3) ? null : r.GetString(3),
            createdAt = r.GetDateTime(4),
            updatedAt = r.GetDateTime(5),
        };
    }
}