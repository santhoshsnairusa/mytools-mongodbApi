using APIServer.Core.Entities;
using MongoDB.Driver;
using System.Collections.Generic;
using System;
using APIServer.Infrastructure.Services;

namespace APIServer.Application.Services
{
    public class EquipmentService
    {
        private readonly IMongoCollection<Equipment> _collection;

        public EquipmentService(MongoService mongoService)
        {
            _collection = mongoService.Database.GetCollection<Equipment>("equipments");
        }

        public List<Equipment> GetAll() => _collection.Find(Builders<Equipment>.Filter.Empty).ToList();

        public Equipment GetById(int id) => _collection.Find(e => e.Id == id).FirstOrDefault();

        public void Insert(Equipment equipment) => _collection.InsertOne(equipment);

        public void InsertMany(List<Equipment> equipments) => _collection.InsertMany(equipments);

        public void DeleteAll() => _collection.DeleteMany(Builders<Equipment>.Filter.Empty);

        public void DeleteById(int id) => _collection.DeleteOne(e => e.Id == id);

        public void Replace(int id, Equipment equipment) => _collection.ReplaceOne(e => e.Id == id, equipment);
    }
}
