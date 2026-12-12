namespace DataEntryApp.models
{
    public class dataEntryPostgres
    {
        public Guid id { get; set; }
        public string fieldA { get; set; } = "";
        public string fieldB { get; set; } = "";
        public string? fieldC { get; set; }
        public DateTime createdAt { get; set; }
        public DateTime updatedAt { get; set; }
    }
}