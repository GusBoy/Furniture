using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureCommon
{
    public class MainProductDirect
    {
        public MainProductDirect()
        {
            Entities = new List<FurnitureCommon.ProductDirect>();
        }

        public string OptionSelected { get; set; }

        public string Description { get; set; }

        public FurnitureCommon.ProductDirect Info { get; set; }
        public List<FurnitureCommon.ProductDirect> Entities { get; set; }
    }

}
