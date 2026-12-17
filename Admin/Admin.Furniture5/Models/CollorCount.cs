using FurnitureDatabase.Model;
using System;
using System.Collections.Generic;
using System.Linq;
namespace Furniture5.Models
{
    public class CollorCount
    {
        public string ColorName { get; set; }
        public int Count { get; set; }
        public List<ViewProduct> ProductInventoryListAll { get; set; }
    }
}