using System;

namespace FurnitureDatabase.Model
{
    public class CoasterProductImportedDTO : BaseDTO
    {
        public string Sku { get; set; }
        public string ProductName { get; set; }

        public DateTime? LastUpdate { get; set; }

        public string FullData { get; set; }

        public string Collection { get; set; }
        public string Category { get; set; }

        public string SubBrandName { get; set; }

        public int? Sync2BC { get; set; }

        public string SyncError { get; set; }

        public DateTime? Sync2BCdate { get; set; }
       
        public string Dimensions { get; set; }

        public double Price { get; set; }
        public int InventoryCount { get; set; }

        public string GroupNumber { get; set; }
        public bool IsMainProductInGroup { get; set; }
        public string Style { get; set; }

        public bool isDuplicatedName { get; set; }

        public bool isDiscontinued { get; set; }
        public string FieldForGrouping { get; set; }
        public string ProductNameForDuplicate { get; set; }
        
    }
}
