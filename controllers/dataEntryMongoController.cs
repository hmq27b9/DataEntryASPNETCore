// controllers/dataEntryMongoController.cs
using DataEntryApp.config;
using DataEntryApp.models;
using MongoDB.Bson;
using MongoDB.Driver;

namespace DataEntryApp.controllers
{
    public static class DataEntryMongoController
    {
        private const string CollectionName = "data_entry_mongo";

        public record EntryDto(string? FieldA, string? FieldB, string? FieldC);

        public static async Task<IResult> List(MongoConfig mongo)
        {
            var col = mongo.GetCollection<DataEntryMongo>(CollectionName);
            var entries = await col.Find(FilterDefinition<DataEntryMongo>.Empty)
                                   .SortByDescending(e => e.CreatedAt)
                                   .ToListAsync();
            return Results.Ok(new { entries });
        }

        public static async Task<IResult> Create(EntryDto dto, MongoConfig mongo)
        {
            if (string.IsNullOrWhiteSpace(dto.FieldA) || string.IsNullOrWhiteSpace(dto.FieldB))
                return Results.BadRequest(new { error = "field_a and field_b are required" });

            var now = DateTime.UtcNow;
            var entry = new DataEntryMongo
            {
                Id = ObjectId.GenerateNewId().ToString(),
                FieldA = dto.FieldA,
                FieldB = dto.FieldB,
                FieldC = dto.FieldC,
                CreatedAt = now,
                UpdatedAt = now,
            };

            var col = mongo.GetCollection<DataEntryMongo>(CollectionName);
            await col.InsertOneAsync(entry);
            return Results.Created($"/api/data-entry-mongo/{entry.Id}", new { entry });
        }

        public static async Task<IResult> Update(string id, EntryDto dto, MongoConfig mongo)
        {
            if (!ObjectId.TryParse(id, out _))
                return Results.BadRequest(new { error = "Invalid id" });

            if (string.IsNullOrWhiteSpace(dto.FieldA) || string.IsNullOrWhiteSpace(dto.FieldB))
                return Results.BadRequest(new { error = "field_a and field_b are required" });

            var col = mongo.GetCollection<DataEntryMongo>(CollectionName);
            var update = Builders<DataEntryMongo>.Update
                .Set(e => e.FieldA, dto.FieldA)
                .Set(e => e.FieldB, dto.FieldB)
                .Set(e => e.FieldC, dto.FieldC)
                .Set(e => e.UpdatedAt, DateTime.UtcNow);

            var updated = await col.FindOneAndUpdateAsync(
                Builders<DataEntryMongo>.Filter.Eq(e => e.Id, id),
                update,
                new FindOneAndUpdateOptions<DataEntryMongo>
                {
                    ReturnDocument = ReturnDocument.After,
                });

            if (updated is null)
                return Results.NotFound(new { error = "Entry not found" });

            return Results.Ok(new { entry = updated });
        }

        public static async Task<IResult> Remove(string id, MongoConfig mongo)
        {
            if (!ObjectId.TryParse(id, out _))
                return Results.BadRequest(new { error = "Invalid id" });

            var col = mongo.GetCollection<DataEntryMongo>(CollectionName);
            await col.DeleteOneAsync(Builders<DataEntryMongo>.Filter.Eq(e => e.Id, id));
            return Results.NoContent();
        }
    }
}