using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureFilter
{
    public class CastomFildBigComerceApi
    {
        public string Name { get; set; }
        public int Count { get; set; }
        public List<int> ProductIds { get; set; } = new List<int>();
        public List<ViewProduct> ProductInventoryListAll { get; set; } = new List<ViewProduct>();
    }
}
