using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Furniture5.Models
{
    public class BigCommerceModel:MainEntity
    {
        public BigCommerceModel()
        {
            // Entities = new List<FurnitureCommon.ProductDirect>();
        }

        public string OptionSelected { get; set; }
        public  FurnitureCommon.ProductDirect Info { get; set; }
        public  List<FurnitureCommon.ProductDirect> Entities { get; set; }
    }
}