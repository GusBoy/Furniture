using System;
using System.Collections.Generic;

namespace FurnitureDatabase.Model
{
   
    public class SkuCategoryBrand : BaseDTO
    {
       public string Category { get; set; }
        public string Sku { get; set; }
        public string BrandName { get; set; }

        public string ComplexSku { get; set; }
        public string ProductName { get; set; }

        public DateTime? LastUpdateFull { get; set; }

    }
}
