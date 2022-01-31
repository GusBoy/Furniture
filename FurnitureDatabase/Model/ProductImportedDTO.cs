using System;

namespace FurnitureDatabase.Model
{


    public class ProductImportedDTO : BaseDTO
    {
        public string Sku { get; set; }
        public string Data { get; set; }

        public DateTime? LastUpdate { get; set; }

        public string FullData { get; set; }

        public string Category { get; set; }

        public string BrandName { get; set; }

        public DateTime? LastUpdateFull { get; set; }

        public string SeriesId { get; set; }
        public string Category { get; set; }
    }
}
