// controllers/dataEntryPostgresController.cs
using DataEntryApp.config;
using DataEntryApp.models;
using Npgsql;

namespace DataEntryApp.controllers
{
    public static class DataEntryPostgresController
    {
        public record EntryDto(string? FieldA, string? FieldB, string? FieldC);

        public static async Task<IResult> List(PostgresConfig pg)
        {
            var entries = new List<DataEntryPostgres>();
            await using var c = await pg.Get().OpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(
                "SELECT id, field_a, field_b, field_c, created_at, updated_at " +
                "FROM data_entry_postgres ORDER BY created_at DESC", c);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
                entries.Add(MapRow(r));
            return Results.Ok(new { entries });
        }

        public static async Task<IResult> Create(EntryDto dto, PostgresConfig pg)
        {
            if (string.IsNullOrWhiteSpace(dto.FieldA) || string.IsNullOrWhiteSpace(dto.FieldB))
                return Results.BadRequest(new { error = "field_a and field_b are required" });

            var id = Guid.NewGuid();
            var now = DateTime.UtcNow;

            await using var c = await pg.Get().OpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(
                "INSERT INTO data_entry_postgres (id, field_a, field_b, field_c) " +
                "VALUES (@id, @a, @b, @c)", c);
            cmd.Parameters.AddWithValue("id", id);
            cmd.Parameters.AddWithValue("a", dto.FieldA);
            cmd.Parameters.AddWithValue("b", dto.FieldB);
            cmd.Parameters.AddWithValue("c", (object?)dto.FieldC ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync();

            var entry = new DataEntryPostgres
            {
                Id = id,
                FieldA = dto.FieldA,
                FieldB = dto.FieldB,
                FieldC = dto.FieldC,
                CreatedAt = now,
                UpdatedAt = now,
            };
            return Results.Created($"/api/data-entry-postgres/{id}", new { entry });
        }

        public static async Task<IResult> Update(Guid id, EntryDto dto, PostgresConfig pg)
        {
            if (string.IsNullOrWhiteSpace(dto.FieldA) || string.IsNullOrWhiteSpace(dto.FieldB))
                return Results.BadRequest(new { error = "field_a and field_b are required" });

            await using var c = await pg.Get().OpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(
                @"UPDATE data_entry_postgres
                  SET field_a=@a, field_b=@b, field_c=@c, updated_at=NOW()
                  WHERE id=@id
                  RETURNING id, field_a, field_b, field_c, created_at, updated_at", c);
            cmd.Parameters.AddWithValue("id", id);
            cmd.Parameters.AddWithValue("a", dto.FieldA);
            cmd.Parameters.AddWithValue("b", dto.FieldB);
            cmd.Parameters.AddWithValue("c", (object?)dto.FieldC ?? DBNull.Value);

            await using var r = await cmd.ExecuteReaderAsync();
            if (!await r.ReadAsync())
                return Results.NotFound(new { error = "Entry not found" });

            return Results.Ok(new { entry = MapRow(r) });
        }

        public static async Task<IResult> Remove(Guid id, PostgresConfig pg)
        {
            await using var c = await pg.Get().OpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(
                "DELETE FROM data_entry_postgres WHERE id=@id", c);
            cmd.Parameters.AddWithValue("id", id);
            await cmd.ExecuteNonQueryAsync();
            return Results.NoContent();
        }

        private static DataEntryPostgres MapRow(NpgsqlDataReader r) => new()
        {
            Id = r.GetGuid(0),
            FieldA = r.GetString(1),
            FieldB = r.GetString(2),
            FieldC = r.IsDBNull(3) ? null : r.GetString(3),
            CreatedAt = r.GetDateTime(4),
            UpdatedAt = r.GetDateTime(5),
        };
    }
}