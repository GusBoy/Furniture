using System;

namespace FurnitureDatabase.Model
{


    public class ProductImportedDTO : BaseDTO
    {
        //ggg
        public string Sku { get; set; }
        public string Data { get; set; }

        public DateTime? LastUpdate { get; set; }

        public string FullData { get; set; }

        public string Category { get; set; }

        public string BrandName { get; set; }

        public float? Price { get; set; }

        public DateTime? LastUpdateFull { get; set; }

        public string SeriesId { get; set; }

        public string Status { get; set; }

        public string ProductName { get; set; }

        public string ProductNameCustom { get; set; }

        public string ComplexSku { get; set; }

        public int? Sync2BC { get; set; }

        public string SyncError { get; set; }

        public DateTime? Sync2BCdate { get; set; }

        public string CategoryWondersign { get; set; }
        
        public string Dimensions { get; set; }
        public bool Subscribe { get; set; }     

        public string Boxes { get; set; }
    }
}
