using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace APIServer.Core.Entities
{
    public class Equipment
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? MongoId { get; set; } // MongoDB _id

        [BsonElement("id")]
        public int Id { get; set; }

        [BsonElement("name")]
        public string? Name { get; set; }

        [BsonElement("code")]
        public string? Code { get; set; }

        [BsonElement("description")]
        public string? Description { get; set; }

        [BsonElement("parentId")]
        public int? ParentId { get; set; }

        [BsonElement("vesselId")]
        public int VesselId { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }
    }
}
