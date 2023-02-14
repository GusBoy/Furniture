using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureDatabase.Model
{
    public class ViewProduct
    {
        public string Sku { get; set; }
        public string Name { get; set; }
        public string Color { get; set; }
        public float? Price { get; set; }
        public string Image { get; set; }
        public string Category { get; set; }
        public string Style { get; set; }
    }
}
