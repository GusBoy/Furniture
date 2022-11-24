using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureDatabase.Model
{
    public class ComplexSkuAndName
    {
        public string ComplexSKU { get; set; }
        public string ProductName { get; set; }

        public string SeriaId { get; set; }
        public string Error { get; set; }
        public List<FurnitureCommon.ProductDirect> Products { get; set; }

        public List<FurnitureCommon.ProductAPI> ProductsApi { get; set; }

        public List<FurnitureCommon.PackageApiFull> ProductsApiFull { get; set; }
    }
}
