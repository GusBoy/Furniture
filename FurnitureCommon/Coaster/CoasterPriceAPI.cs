using System.Collections.Generic;

namespace FurnitureCommon
{
    public class PriceList
    {
        public string WarehouseCode { get; set; }
        public string ProductNumber { get; set; }
        public double Price { get; set; }
        public double MAP { get; set; }
    }

    public class CoasterPriceAPI
    {
        public string PriceCode { get; set; }
        public List<PriceList> PriceList { get; set; }
    }
    
}
