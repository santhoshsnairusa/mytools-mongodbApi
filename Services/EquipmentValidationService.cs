using APIServer.Core.Entities;
using System.Collections.Generic;
using System.Linq;
using APIServer.Controllers;

namespace APIServer.Services
{
    public class EquipmentValidationService
    {
        public int GetLastId(List<Equipment> existingEquipments)
        {
            return existingEquipments.Count > 0 ? existingEquipments.Max(e => e.Id) : 0;
        }

        public bool Exists(List<Equipment> existingEquipments, Equipment eq)
        {
            return existingEquipments.Any(e => e.Code == eq.Code && e.ParentId == eq.ParentId);
        }
    }
}
