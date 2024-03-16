using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureDatabase.Model
{
    public class ShopifyVariant
    {
        public ShopifyVariant()
        {
          
        }
    

        public Guid  Id{ get; set; }
      
        public long SyncId { get; set; }

        public long SyncProdId { get; set; }

        public long SyncVariantId { get; set; }
       
    }
}
