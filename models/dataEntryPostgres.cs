// models/dataEntryPostgres.cs
namespace DataEntryApp.models
{
    public class DataEntryPostgres
    {
        public Guid Id { get; set; }
        public string FieldA { get; set; } = "";
        public string FieldB { get; set; } = "";
        public string? FieldC { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}