using Microsoft.Extensions.Configuration;
using MongoDB.Driver;

namespace APIServer.Infrastructure.Services
{
    public class MongoService
    {
        private readonly MongoClient _client;
        public IMongoDatabase Database { get; }

        public MongoService(IConfiguration configuration)
        {
            var connectionString = configuration["Mongo:ConnectionString"];
            var databaseName = configuration["Mongo:DatabaseName"];
            _client = new MongoClient(connectionString);

            // Check if database exists, else create by creating a collection
            var dbList = _client.ListDatabaseNames().ToList();
            if (!dbList.Contains(databaseName))
            {
                var db = _client.GetDatabase(databaseName);
                db.CreateCollection("__init__"); // Create a dummy collection to initialize DB
                Database = db;
            }
            else
            {
                Database = _client.GetDatabase(databaseName);
            }
        }

        public IMongoDatabase GetDatabase(string dbName)
        {
            return _client.GetDatabase(dbName);
        }
    }
}
