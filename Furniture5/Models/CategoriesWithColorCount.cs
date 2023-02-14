using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Furniture5.Models
{
    public class CategoryWithColorCount
    {
        public string CategoryName {get; set;}
        public List<CollorCount> CollorsCount { get; set; }
    }
}