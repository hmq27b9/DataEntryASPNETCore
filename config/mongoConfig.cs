// config/mongoConfig.cs
using MongoDB.Driver;

namespace DataEntryApp.config
{
    public sealed class MongoConfig
    {
        private readonly MongoClient _client;
        private readonly IMongoDatabase _db;

        public MongoConfig(IConfiguration cfg)
        {
            var uri = cfg["MONGODB_URI"]
                      ?? throw new InvalidOperationException("MONGODB_URI missing from .env");

            var mongoUrl = MongoUrl.Create(uri);
            var dbName = mongoUrl.DatabaseName
                         ?? cfg["MONGODB_DB"]
                         ?? "dataentry_mongo";

            _client = new MongoClient(mongoUrl);
            _db = _client.GetDatabase(dbName);
        }

        public IMongoDatabase GetDatabase() => _db;

        public IMongoCollection<T> GetCollection<T>(string name) =>
            _db.GetCollection<T>(name);
    }
}