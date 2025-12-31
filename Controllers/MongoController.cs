using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using System.Collections.Generic;
using System.Threading.Tasks;


namespace APIServer.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MongoController : ControllerBase
    {
        [HttpPost("database/create")]
        public async Task<IActionResult> Create([FromBody] ConnectRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.ConnectionString) || string.IsNullOrWhiteSpace(request.DatabaseName))
                return BadRequest("ConnectionString and DatabaseName are required.");

            try
            {
                var client = new MongoClient(request.ConnectionString);
                var db = client.GetDatabase(request.DatabaseName);
                // Create a dummy collection to force database creation
                var collection = db.GetCollection<dynamic>("__init__");
                await collection.InsertOneAsync(new { createdAt = System.DateTime.UtcNow });
                return Ok($"Database '{request.DatabaseName}' created (or already exists).");
            }
            catch (System.Exception ex)
            {
                return BadRequest($"Failed to create database: {ex.Message}");
            }
        }

        [HttpPost("database/delete")]
        public IActionResult Delete([FromBody] ConnectRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.ConnectionString) || string.IsNullOrWhiteSpace(request.DatabaseName))
                return BadRequest("ConnectionString and DatabaseName are required.");

            try
            {
                var client = new MongoClient(request.ConnectionString);
                client.DropDatabase(request.DatabaseName);
                return Ok($"Database '{request.DatabaseName}' deleted.");
            }
            catch (System.Exception ex)
            {
                return BadRequest($"Failed to delete database: {ex.Message}");
            }
        }

        public class ConnectRequest
        {
            public string? ConnectionString { get; set; }
            public string? DatabaseName { get; set; } // Optional for connect, required for create/delete
        }

        [HttpPost("connect")]
        public ActionResult<List<string>> Connect([FromBody] ConnectRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.ConnectionString))
                return BadRequest("Connection string is required.");

            try
            {
                var client = new MongoClient(request.ConnectionString);
                var dbs = client.ListDatabaseNames().ToList();
                return Ok(dbs);
            }
            catch (System.Exception ex)
            {
                return BadRequest($"Failed to connect: {ex.Message}");
            }
        }
    }
}