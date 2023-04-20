using System.Collections.Generic;

namespace Furniture5.Models
{
    public class CoasterProductListViewModel
    {
        public List<CoasterProductView> Products { get; set; }
        public int CountOfProductsWithoutImage { get; set; }
    }
}