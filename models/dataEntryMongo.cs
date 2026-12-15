// models/dataEntryMongo.cs
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace DataEntryApp.models
{
    public class DataEntryMongo
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        [BsonElement("_id")]
        public string Id { get; set; } = "";

        [BsonElement("field_a")]
        public string FieldA { get; set; } = "";

        [BsonElement("field_b")]
        public string FieldB { get; set; } = "";

        [BsonElement("field_c")]
        [BsonIgnoreIfNull]
        public string? FieldC { get; set; }

        [BsonElement("created_at")]
        public DateTime CreatedAt { get; set; }

        [BsonElement("updated_at")]
        public DateTime UpdatedAt { get; set; }
    }
}