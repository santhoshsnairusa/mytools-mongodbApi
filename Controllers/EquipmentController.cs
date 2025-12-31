using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using APIServer.Application.Services;
using APIServer.Core.Entities;
using MongoDB.Bson;
using System.Collections.Generic;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.IO;

namespace APIServer.Controllers
{

    [ApiController]
    [Route("api/[controller]")]
    public class EquipmentController : ControllerBase
    {
        private readonly EquipmentService _equipmentService;
        private readonly EquipmentValidationService _validationService;

        public EquipmentController(EquipmentService equipmentService, EquipmentValidationService validationService)
        {
            _equipmentService = equipmentService;
            _validationService = validationService;
        }
        [HttpGet("connect/pms")]
        public ActionResult<bool> ConnectPms()
        {
            try
            {
                // Try to list collections to check connection
                var all = _equipmentService.GetAll();
                return Ok(true);
            }
            catch
            {
                return Ok(false);
            }
        }

        [HttpGet]
        public ActionResult<IEnumerable<Equipment>> Get()
        {
            var equipments = _equipmentService.GetAll();
            return Ok(equipments);
        }


        [HttpGet("{id}")]
        public ActionResult<Equipment> Get(int id)
        {
            var equipment = _equipmentService.GetById(id);
            if (equipment == null)
                return NotFound();
            return Ok(equipment);
        }


        [HttpPost]
        public ActionResult<Equipment> Post([FromBody] Equipment equipment)
        {
            _equipmentService.Insert(equipment);
            return CreatedAtAction(nameof(Get), new { id = equipment.Id }, equipment);
        }


        [HttpPut("{id}")]
        public IActionResult Put(int id, [FromBody] Equipment equipment)
        {
            var existing = _equipmentService.GetById(id);
            if (existing == null)
                return NotFound();
            _equipmentService.Replace(id, equipment);
            return NoContent();
        }


        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            var existing = _equipmentService.GetById(id);
            if (existing == null)
                return NotFound();
            _equipmentService.DeleteById(id);
            return NoContent();
        }

        [HttpPost("seed")]
        public IActionResult Seed([FromBody] List<SeedEquipmentDto> newEquipments)
        {
            if (newEquipments == null || newEquipments.Count == 0)
                return BadRequest("No equipment data provided.");

            var existingEquipments = _equipmentService.GetAll();
            int lastId = _validationService.GetLastId(existingEquipments);
            var now = DateTime.UtcNow;

            var toInsert = new List<Equipment>();
            foreach (var dto in newEquipments)
            {
                var eq = new Equipment
                {
                    Name = dto.Name,
                    Code = dto.Code,
                    Description = dto.Description,
                    ParentId = dto.ParentId,
                    VesselId = dto.VesselId,
                };
                if (!_validationService.Exists(existingEquipments, eq))
                {
                    lastId++;
                    eq.Id = lastId;
                    eq.CreatedAt = now;
                    toInsert.Add(eq);
                }
            }

            if (toInsert.Count > 0)
                _equipmentService.InsertMany(toInsert);

            return Ok($"Inserted {toInsert.Count} new equipment records.");
        }

        public class SeedEquipmentDto
        {
            public string? Name { get; set; }
            public string? Code { get; set; }
            public string? Description { get; set; }
            public int? ParentId { get; set; }
            public int VesselId { get; set; }
        }

        [HttpGet("parent/{id?}")]
        public ActionResult<IEnumerable<Equipment>> GetByParent(int? id = null)
        {
            var all = _equipmentService.GetAll();
            if (!id.HasValue || id.Value == 0)
            {
                var parents = all.FindAll(e => e.ParentId == null);
                return Ok(parents);
            }
            else
            {
                var children = all.FindAll(e => e.ParentId == id.Value);
                return Ok(children);
            }
        }

        [HttpGet("tree/{id}")]
        public ActionResult<List<Equipment>> GetParentTree(int id)
        {
            var all = _equipmentService.GetAll();
            var tree = new List<Equipment>();
            var current = all.FirstOrDefault(e => e.Id == id);
            while (current != null)
            {
                tree.Add(current);
                if (current.ParentId == null)
                    break;
                current = all.FirstOrDefault(e => e.Id == current.ParentId);
            }
            tree.Reverse();
            return Ok(tree);
        }
    }

    // Equipment class moved to Core/Entities/Equipment.cs
}
