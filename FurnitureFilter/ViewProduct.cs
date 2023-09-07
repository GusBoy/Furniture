using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureFilter
{
    public class ViewProduct
    {
        public int ID { get; set; } 
        public string Sku { get; set; }
        public string Name { get; set; }
        public float? SalePrice { get; set; }
        public string PriceStr { get; set; }
        public string MonthlyPrice { get; set; }
        public string RetailPriceStr { get; set; }
        public string SalePriceStr { get; set; }
        public string Image { get; set; }
        public string Category { get; set; }
        public string CategoryUrl { get; set; }
        public string DetailsUrl { get; set; }
        public float? Width { get; set; }
        public float? Depth { get; set; }
        public float? Height { get; set; }
        public float? Weight { get; set; }
        public string WidthStr { get; set; }
        public string DepthStr { get; set; }       
        public string MinPriceStr { get; set; } 
        public string MaxPriceStr { get; set; }
        public string HeightStr { get; set; }
        public string WeightStr { get; set; }
        public string BrandName { get; set; }
        public int BrandID { get; set; }
        public string Dimensions { get; set; }
        public int IsStock { get; set; } = 0;
        public int Inventory_level { get; set; }
        public int Inventory_warning_level { get; set; }
        public string Inventory_tracking { get; set; }
        public bool IsFeatured { get; set; }
        public int SortOrder { get; set; }
        public int TotalSold { get; set; }

        public List<CustomField> CustomField { get; set; } = new List<CustomField>();
    }

    public class CustomField
    {
        public string Name { get; set; }
        public string Value { get; set; }
        public int ID { get; set; }
    }
}
