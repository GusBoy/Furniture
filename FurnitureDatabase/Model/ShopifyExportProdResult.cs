using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureDatabase.Model
{
    public class ShopifyExportProdResult
    {
        public ShopifyExportProdResult()
        {
            Processed = false;
        }
        public bool Processed { get; set; }

        public string Customer { get; set; }
        public string Sku { get; set; }
        public long SyncId { get; set; }
        public DateTime? SyncDate { get; set; }
        public string SyncError { get; set; }

        public string Url { get; set; }

        public string ComplexSku { get; set; }
    }
}
