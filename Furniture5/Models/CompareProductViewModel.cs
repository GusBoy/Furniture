using FurnitureDatabase.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Furniture5.Models
{
    public class CompareProductViewModel
    {
        public List<ComparedProductResult> ProductsWithDifferentPrice { get; set; }
    }

    public class ComparedProductResult
    {
        public string Sku { get; set; }
        public string ComplexSku { get; set; }
        public string ProductName { get; set; }
        public double PriceAPI { get; set; }
        public double PriceDirect { get; set; }

    }
}