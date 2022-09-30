using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureCommon
{
    public class GroupMainProductDirect
    {
        public GroupMainProductDirect()
        {
            Entities = new List<FurnitureCommon.MainProductDirect>();
        }

        public string Description { get; set; }
        
        public List<FurnitureCommon.MainProductDirect> Entities { get; set; }
    }

}
