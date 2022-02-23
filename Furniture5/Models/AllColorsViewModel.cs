using FurnitureDatabase.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Furniture5.Models
{
    public class AllColorsViewModel
    {
        public List<ColorSwatchURL> colors { get; set; }
        public List<ColorSwatchURL> colorsWithoutHexAndSwatch { get; set; }
    }
}