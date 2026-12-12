// models/user.cs
namespace DataEntryApp.models
{
    public class User  // ← capitalize
    {
        public int id { get; set; }
        public string username { get; set; } = "";
        public string email { get; set; } = "";
        public string passwordHash { get; set; } = "";
    }
}