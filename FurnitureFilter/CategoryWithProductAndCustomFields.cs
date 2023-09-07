using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BigCommerceAPI.Data;

namespace FurnitureFilter
{
    public class CategoryWithColorCount
    {
        public string CategoryName { get; set; }
        public List<CastomFildBigComerceApi> CollorsCount { get; set; }
    }

    public class CategoryWithProductAndCustomFields
    {
        public string Updated { get; set; }
        public string CategoryName { get; set; }
        public string CategoryUrl { get; set; }
        public List<ListCastomFildsBigComerceApi> CustomFilds { get; set; } = new List<ListCastomFildsBigComerceApi>();
        public List<ProductReturnByCategory> Products { get; set; }
        public List<ViewProduct> ProductsView { get; set; } = new List<ViewProduct>();
        public List<FilterBigComerce> Filters { get; set; } = new List<FilterBigComerce>();
    }

    public class ListCastomFildsBigComerceApi
    {
        public string CustomFieldName { get; set; }
        public List<CastomFildBigComerceApi> CastomFields { get; set; } = new List<CastomFildBigComerceApi>();
    }

    public class FilterBigComerce
    {
        public string Name { get; set; }
        public List<string> Items { get; set; }
    }
}
