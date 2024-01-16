using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureDatabase.Model
{
    public class ShopifyExportProdResult
    {
        public string Customer { get; set; }
        public string Sku { get; set; }
        public long SyncId { get; set; }
        public DateTime? SyncDate { get; set; }
        public string SyncError { get; set; }
    }
}
