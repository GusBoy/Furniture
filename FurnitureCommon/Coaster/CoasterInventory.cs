using System.Collections.Generic;

namespace FurnitureCommon
{
    public class Incoming
    {
        public int Qty { get; set; }
        public string Eta { get; set; }
    }

    public class InventoryList
    {
        public string ProductNumber { get; set; }
        public int QtyAvail { get; set; }
        public List<Incoming> Incoming { get; set; }
    }

    public class CoasterInventoryAPI
    {
        public string WarehouseCode { get; set; }
        public List<InventoryList> InventoryList { get; set; }
    }

}
