using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace APIServer.API.Controllers
{
    /// <summary>
    /// MongoDynamicController provides endpoints for dynamic MongoDB operations:
    /// - List collections in a database
    /// - Create a new collection (table) in a database
    /// - Insert documents into any collection
    /// - Retrieve all documents from any collection
    /// These endpoints are useful for generic admin/data tasks and dynamic schema scenarios.
    /// </summary>
    [ApiController]
    [Route("api/mongo")]
    public class MongoDynamicController : ControllerBase
    {
        private readonly APIServer.Infrastructure.Services.MongoService _mongoService;

        public MongoDynamicController(APIServer.Infrastructure.Services.MongoService mongoService)
        {
            _mongoService = mongoService;
        }

        /// <summary>
        /// Lists all MongoDB databases using the default connection string.
        /// </summary>
        /// <returns>List of database names.</returns>
        [HttpGet("database")]
        public ActionResult<List<string>> ListDatabases()
        {
            // Use the MongoClient from the service to list all databases
            var clientField = typeof(APIServer.Infrastructure.Services.MongoService)
                .GetField("_client", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var client = clientField?.GetValue(_mongoService) as MongoDB.Driver.MongoClient;
            if (client == null)
                return StatusCode(500, "MongoClient not available.");
            var dbs = client.ListDatabaseNames().ToList();
            return Ok(dbs);
        }

        /// <summary>
        /// Gets the list of all collections (tables) in the specified MongoDB database.
        /// </summary>
        /// <param name="database">The name of the MongoDB database.</param>
        /// <returns>List of collection names.</returns>
        [HttpGet("{database}/collections")]
        public ActionResult<List<string>> GetCollections(string database)
        {
            var db = _mongoService.GetDatabase(database);
            var collections = db.ListCollectionNames().ToList();
            return Ok(collections);
        }

        /// <summary>
        /// Creates a new collection (table) in the specified MongoDB database.
        /// </summary>
        /// <param name="database">The name of the MongoDB database.</param>
        /// <param name="tableName">The name of the new collection (table) to create.</param>
        /// <returns>Success message if created.</returns>
        [HttpPost("{database}/createtable/{tableName}")]
        public async Task<IActionResult> CreateTable(string database, string tableName)
        {
            var db = _mongoService.GetDatabase(database);
            // Create a collection (table) if it doesn't exist
            await db.CreateCollectionAsync(tableName);
            return Ok($"Table '{tableName}' created in database '{database}'.");
        }

        /// <summary>
        /// Inserts one or more documents (JSON objects) into the specified collection (table) in the given database.
        /// Accepts either a single object or an array of objects.
        /// </summary>
        /// <param name="database">The name of the MongoDB database.</param>
        /// <param name="tableName">The name of the collection (table).</param>
        /// <param name="documents">The JSON document(s) to insert (object or array).</param>
        /// <returns>Success message if inserted.</returns>
        [HttpPost("{database}/{tableName}")]
        public async Task<IActionResult> InsertDocuments(string database, string tableName, [FromBody] System.Text.Json.JsonElement documents)
        {
            database = (database ?? string.Empty).Trim();
            tableName = (tableName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(database) || string.IsNullOrWhiteSpace(tableName))
                return BadRequest("Database and table name must not be empty or whitespace.");
            if (database.Contains(" ") || tableName.Contains(" "))
                return BadRequest("Database and table name must not contain spaces.");
            if (documents.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                var docs = new List<MongoDB.Bson.BsonDocument>();
                foreach (var el in documents.EnumerateArray())
                {
                    if (el.ValueKind != System.Text.Json.JsonValueKind.Object)
                        return BadRequest("Each item in the array must be a JSON object.");
                    docs.Add(MongoDB.Bson.Serialization.BsonSerializer.Deserialize<MongoDB.Bson.BsonDocument>(el.GetRawText()));
                }
                if (docs.Count == 0)
                    return BadRequest("At least one record is required in the array.");
                var db = _mongoService.GetDatabase(database);
                var collection = db.GetCollection<MongoDB.Bson.BsonDocument>(tableName);
                await collection.InsertManyAsync(docs);
                return Ok($"Inserted {docs.Count} documents.");
            }
            else if (documents.ValueKind == System.Text.Json.JsonValueKind.Object)
            {
                var db = _mongoService.GetDatabase(database);
                var collection = db.GetCollection<MongoDB.Bson.BsonDocument>(tableName);
                var doc = MongoDB.Bson.Serialization.BsonSerializer.Deserialize<MongoDB.Bson.BsonDocument>(documents.GetRawText());
                await collection.InsertOneAsync(doc);
                return Ok("Inserted 1 document.");
            }
            else
            {
                return BadRequest("Request body must be a JSON object or an array of objects with at least one record.");
            }
        }

        /// <summary>
        /// Gets all documents from the specified collection (table) in the given database.
        /// </summary>
        /// <param name="database">The name of the MongoDB database.</param>
        /// <param name="tableName">The name of the collection (table).</param>
        /// <returns>List of documents in the collection.</returns>
        [HttpGet("{database}/{tableName}")]
        public async Task<IActionResult> GetDocuments(string database, string tableName)
        {
            database = (database ?? string.Empty).Trim();
            tableName = (tableName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(database) || string.IsNullOrWhiteSpace(tableName))
                return BadRequest("Database and table name must not be empty or whitespace.");
            if (database.Contains(" ") || tableName.Contains(" "))
                return BadRequest("Database and table name must not contain spaces.");
            var db = _mongoService.GetDatabase(database);
            var collection = db.GetCollection<object>(tableName);
            var docs = await collection.Find(Builders<object>.Filter.Empty).ToListAsync();
            return Ok(docs);
        }

        /// <summary>
        /// Replaces (upserts) one or more documents in the specified collection (table) in the given database.
        /// If a document contains an _id, it will be replaced; otherwise, it will be inserted as new.
        /// </summary>
        /// <param name="database">The name of the MongoDB database.</param>
        /// <param name="tableName">The name of the collection (table).</param>
        /// <param name="documents">The JSON document(s) to upsert (object or array).</param>
        /// <returns>Success message with upserted count.</returns>
        [HttpPut("{database}/{tableName}")]
        public async Task<IActionResult> ReplaceDocuments(string database, string tableName, [FromBody] System.Text.Json.JsonElement documents)
        {
            database = (database ?? string.Empty).Trim();
            tableName = (tableName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(database) || string.IsNullOrWhiteSpace(tableName))
                return BadRequest("Database and table name must not be empty or whitespace.");
            if (database.Contains(" ") || tableName.Contains(" "))
                return BadRequest("Database and table name must not contain spaces.");
            var db = _mongoService.GetDatabase(database);
            var collection = db.GetCollection<MongoDB.Bson.BsonDocument>(tableName);
            int upserted = 0;
            if (documents.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                foreach (var el in documents.EnumerateArray())
                {
                    var doc = MongoDB.Bson.Serialization.BsonSerializer.Deserialize<MongoDB.Bson.BsonDocument>(el.GetRawText());
                    if (doc.Contains("_id"))
                    {
                        var filter = MongoDB.Bson.Serialization.BsonSerializer.Deserialize<MongoDB.Bson.BsonDocument>($"{{ \"_id\": {doc["_id"]} }}");
                        await collection.ReplaceOneAsync(filter, doc, new MongoDB.Driver.ReplaceOptions { IsUpsert = true });
                    }
                    else
                    {
                        await collection.InsertOneAsync(doc);
                    }
                    upserted++;
                }
            }
            else
            {
                var doc = MongoDB.Bson.Serialization.BsonSerializer.Deserialize<MongoDB.Bson.BsonDocument>(documents.GetRawText());
                if (doc.Contains("_id"))
                {
                    var filter = MongoDB.Bson.Serialization.BsonSerializer.Deserialize<MongoDB.Bson.BsonDocument>($"{{ \"_id\": {doc["_id"]} }}");
                    await collection.ReplaceOneAsync(filter, doc, new MongoDB.Driver.ReplaceOptions { IsUpsert = true });
                }
                else
                {
                    await collection.InsertOneAsync(doc);
                }
                upserted = 1;
            }
            return Ok($"Upserted {upserted} document(s).");
        }

        /// <summary>
        /// Deletes documents from the specified collection (table) in the given database by filter.
        /// </summary>
        /// <param name="database">The name of the MongoDB database.</param>
        /// <param name="tableName">The name of the collection (table).</param>
        /// <param name="filter">The filter JSON to select documents to delete.</param>
        /// <returns>Count of deleted documents.</returns>
        [HttpDelete("{database}/{tableName}")]
        public async Task<IActionResult> DeleteDocuments(string database, string tableName, [FromBody] System.Text.Json.JsonElement filter)
        {
            database = (database ?? string.Empty).Trim();
            tableName = (tableName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(database) || string.IsNullOrWhiteSpace(tableName))
                return BadRequest("Database and table name must not be empty or whitespace.");
            if (database.Contains(" ") || tableName.Contains(" "))
                return BadRequest("Database and table name must not contain spaces.");
            var db = _mongoService.GetDatabase(database);
            var collection = db.GetCollection<MongoDB.Bson.BsonDocument>(tableName);
            MongoDB.Bson.BsonDocument filterDoc;
            if (filter.ValueKind == System.Text.Json.JsonValueKind.Undefined || filter.ValueKind == System.Text.Json.JsonValueKind.Null)
            {
                filterDoc = new MongoDB.Bson.BsonDocument(); // No filter: delete all
            }
            else if (filter.ValueKind == System.Text.Json.JsonValueKind.Object)
            {
                filterDoc = MongoDB.Bson.Serialization.BsonSerializer.Deserialize<MongoDB.Bson.BsonDocument>(filter.GetRawText());
            }
            else
            {
                return BadRequest("Filter must be a JSON object or omitted to delete all records.");
            }
            var result = await collection.DeleteManyAsync(filterDoc);
            return Ok($"Deleted {result.DeletedCount} document(s).");
        }

        /// <summary>
        /// Updates documents in the specified collection (table) in the given database by filter.
        /// </summary>
        /// <param name="database">The name of the MongoDB database.</param>
        /// <param name="tableName">The name of the collection (table).</param>
        /// <param name="filter">The filter JSON to select documents to update.</param>
        /// <param name="update">The update JSON (MongoDB update operators, e.g. { "$set": { ... } }).</param>
        /// <returns>Count of updated documents.</returns>
        [HttpPatch("{database}/{tableName}")]
        public async Task<IActionResult> UpdateDocuments(string database, string tableName, [FromBody] System.Text.Json.JsonElement body)
        {
            database = (database ?? string.Empty).Trim();
            tableName = (tableName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(database) || string.IsNullOrWhiteSpace(tableName))
                return BadRequest("Database and table name must not be empty or whitespace.");
            if (database.Contains(" ") || tableName.Contains(" "))
                return BadRequest("Database and table name must not contain spaces.");
            if (!body.TryGetProperty("filter", out var filterElem) || !body.TryGetProperty("update", out var updateElem))
                return BadRequest("Body must contain 'filter' and 'update' properties.");
            var db = _mongoService.GetDatabase(database);
            var collection = db.GetCollection<MongoDB.Bson.BsonDocument>(tableName);
            var filterDoc = MongoDB.Bson.Serialization.BsonSerializer.Deserialize<MongoDB.Bson.BsonDocument>(filterElem.GetRawText());
            var updateDoc = MongoDB.Bson.Serialization.BsonSerializer.Deserialize<MongoDB.Bson.BsonDocument>(updateElem.GetRawText());
            var result = await collection.UpdateManyAsync(filterDoc, updateDoc);
            return Ok($"Updated {result.ModifiedCount} document(s).");
        }
    }
}
