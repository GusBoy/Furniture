using FurnitureDatabase.Model;
using System;
using System.Collections.Generic;

namespace Furniture5.Models
{
    public class CoasterProductView
    {
        public CoasterProductImportedDTO Product { get; set; }

        public string MainImageURL { get; set; }
        public List<string> ImageURLs { get; set; }
        public string Description { get; set; }
        public string Sku { get; set; }
    }
}