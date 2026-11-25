using System;
using System.Collections.Generic;

namespace FurnitureFeed
{
    // ---- what a catalog source returns (no dependency on the platform's API types) ----

    public class CatalogCategory
    {
        public int Id { get; set; }
        public int? ParentId { get; set; }
        public string Name { get; set; }
        /// <summary>Page address of the category, e.g. "/bedroom/beds/"; null or empty when the category has no page.</summary>
        public string Path { get; set; }
        /// <summary>Position among its siblings in the store's menu (the platform's sort_order).</summary>
        public int SortOrder { get; set; }
    }

    public class CatalogBrand
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public class CatalogProduct
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Sku { get; set; }
        public float Price { get; set; }
        public float SalePrice { get; set; }
        public float RetailPrice { get; set; }
        public float? Width { get; set; }
        public float? Height { get; set; }
        public float? Depth { get; set; }
        public float? Weight { get; set; }
        public int BrandId { get; set; }
        /// <summary>The picture the product list shows: thumbnail, else the first image; empty when the product has none.</summary>
        public string ImageUrl { get; set; }
        public string DetailsUrl { get; set; }
        public int[] CategoryIds { get; set; } = new int[0];
        public List<CatalogOption> Options { get; set; } = new List<CatalogOption>();
        public List<CatalogField> CustomFields { get; set; } = new List<CatalogField>();
        public int InventoryLevel { get; set; }
        public int InventoryWarningLevel { get; set; }
        public string InventoryTracking { get; set; }
        public bool IsFeatured { get; set; }
        public int SortOrder { get; set; }
        public int TotalSold { get; set; }
    }

    public class CatalogOption
    {
        public string DisplayName { get; set; }
        public List<string> Labels { get; set; } = new List<string>();
    }

    public class CatalogField
    {
        public string Name { get; set; }
        public string Value { get; set; }
    }

    // ---- what is written to the files: the shape the old client already reads (ViewProduct, CategoryWithProductAndCustomFields) ----

    public class FeedProduct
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
        public int IsStock { get; set; }
        public int Inventory_level { get; set; }
        public int Inventory_warning_level { get; set; }
        public string Inventory_tracking { get; set; }
        public bool IsFeatured { get; set; }
        public int SortOrder { get; set; }
        public int TotalSold { get; set; }
        public List<FeedField> CustomField { get; set; } = new List<FeedField>();
        /// <summary>
        /// The product's own categories that lie inside the file it is written to (the category and its subcategories), so the client can
        /// place it in the subcategory tree. Null where no tree is written.
        /// </summary>
        public int[] CategoryIds { get; set; }
    }

    /// <summary>One subcategory of a category file: the client draws the Category facet as a tree from these.</summary>
    public class FeedSubcategory
    {
        public int Id { get; set; }
        /// <summary>The category of the file itself for a direct child.</summary>
        public int ParentId { get; set; }
        public string Name { get; set; }
        /// <summary>Page address, lower case; null when the category has no page.</summary>
        public string Path { get; set; }
        public int SortOrder { get; set; }
    }

    public class FeedField
    {
        public string Name { get; set; }
        public string Value { get; set; }
        public int ID { get; set; }
    }

    public class FacetValue
    {
        public string Name { get; set; }
        public int Count { get; set; }
        /// <summary>Positions in the ProductsView of the same file.</summary>
        public List<int> ProductIds { get; set; } = new List<int>();
        public List<FeedProduct> ProductInventoryListAll { get; set; } = new List<FeedProduct>();
    }

    public class Facet
    {
        public string CustomFieldName { get; set; }
        public List<FacetValue> CastomFields { get; set; } = new List<FacetValue>();
    }

    public class CategoryFeed
    {
        public string Updated { get; set; }
        public string CategoryName { get; set; }
        public string CategoryUrl { get; set; }
        public List<Facet> CustomFilds { get; set; } = new List<Facet>();
        public List<object> Products { get; set; } = new List<object>();
        public List<FeedProduct> ProductsView { get; set; } = new List<FeedProduct>();
        public List<object> Filters { get; set; } = new List<object>();
        /// <summary>
        /// Every visible subcategory below this category, at any depth (empty for a leaf). Null when the store turned off the Category facet
        /// or the products of subcategories: then the client keeps the flat Category facet.
        /// </summary>
        public List<FeedSubcategory> Subcategories { get; set; }
    }

    /// <summary>A visible product that has no SKU: reported, never fixed in the store.</summary>
    public class ProductWithoutSku
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }
}
