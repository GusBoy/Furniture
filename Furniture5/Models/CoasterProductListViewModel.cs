using FurnitureDatabase.Model;
using System.Collections.Generic;

namespace Furniture5.Models
{
    public class CoasterProductListViewModel
    {
        public List<CoasterProductProcessed> Products { get; set; }
        public int CountOfAllProducts { get; set; }
        public int CountOfProductsWithoutImage { get; set; }
        public int CountOfProductsWithoutWeight { get; set; }
        
        public int CountOfProductsOutOfStock { get; set; }

        public int CountOfProductsWithoutDescription { get; set; }
    }
}