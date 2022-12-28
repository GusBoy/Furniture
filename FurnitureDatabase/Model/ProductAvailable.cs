using System;

namespace FurnitureDatabase.Model
{
   
    public class ProductAvailableDTO : BaseDTO
    {
        public long ProductAvalaibleId { get; set; }
        public string Sku { get; set; }
        public int? Quantity { get; set; }

        public float? Price { get; set; }

        public DateTime? LastUpdate { get; set; }

        public DateTime? LastUpdateFull { get; set; }

        public bool? IsOutOfStock { get; set; }

        public bool? Unavailable { get; set; } 
        
        public string Warehouse { get; set; }

        public string Customer { get; set; }
    }
}
