using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace FurnitureFeed
{
    /// <summary>Per-store switches the transformation reads. Names follow the store's settings.</summary>
    public class MapperSettings
    {
        /// <summary>Do not merge the products of subcategories into the parent category.</summary>
        public bool DontLoadProductsFromSubCats { get; set; }

        /// <summary>No "Category" facet.</summary>
        public bool DontAddCatsToFilter { get; set; }

        /// <summary>Whitelist of custom field names that become facets; empty = no restriction.</summary>
        public IList<string> FilterList { get; set; } = new List<string>();

        /// <summary>Product options (Size, ...) become facets. As in the reference, they are left out when a whitelist is given.</summary>
        public bool IncludeOptions { get; set; } = true;

        /// <summary>
        /// Picture for a product that has none. Empty (the default) drops such a product from the files, as the
        /// reference does; a store may set its own picture here. Never an address of another store.
        /// </summary>
        public string PlaceholderImage { get; set; }
    }

    /// <summary>
    /// Catalog data -> the data of the filter files. Pure: no network, no files, no clock (the caller passes the time), so every rule
    /// is checked on saved responses. The rules are those of GraphqlAdapter (src/fillProduct.js, dimensions.js, category.js,
    /// all-products.js), which was compared with the files published on orange5.
    /// </summary>
    public class FeedMapper
    {
        private static readonly CultureInfo En = new CultureInfo("en-US");

        private readonly MapperSettings settings;
        private readonly Dictionary<int, string> brandNames;
        private readonly Dictionary<int, ProductWithoutSku> withoutSku = new Dictionary<int, ProductWithoutSku>();

        public FeedMapper(MapperSettings settings, IEnumerable<CatalogBrand> brands)
        {
            this.settings = settings ?? new MapperSettings();
            brandNames = new Dictionary<int, string>();
            foreach (var b in brands ?? Enumerable.Empty<CatalogBrand>())
            {
                if (b != null && !brandNames.ContainsKey(b.Id)) brandNames[b.Id] = b.Name ?? "";
            }
        }

        /// <summary>Products seen so far that are in the files but have no SKU (the generator only reports them).</summary>
        public IList<ProductWithoutSku> ProductsWithoutSku
        {
            get { return withoutSku.Values.OrderBy(p => p.Id).ToList(); }
        }

        /// <summary>"/Bedroom/Beds/" and "/bedroom/beds" are the same address.</summary>
        public static string NormalizePath(string path)
        {
            return (path ?? "").Trim().ToLowerInvariant().TrimEnd('/');
        }

        // ---------- one product ----------

        /// <summary>
        /// One product as the files carry it, or null when it does not belong there (no name, no picture and no placeholder).
        /// </summary>
        /// <param name="categoryName">Name of the category being built (goes to <c>Category</c>).</param>
        /// <param name="catName">Name for the "Category" facet (the subcategory the product came from).</param>
        public FeedProduct MapProduct(CatalogProduct p, string categoryName, string catName)
        {
            if (p == null || string.IsNullOrEmpty(p.Name)) return null;
            var image = string.IsNullOrEmpty(p.ImageUrl) ? settings.PlaceholderImage : p.ImageUrl;
            if (string.IsNullOrEmpty(image)) return null;

            var filterList = settings.FilterList ?? new List<string>();
            Func<string, bool> inFilterList = name => filterList.Any(f => string.Equals(f, name, StringComparison.OrdinalIgnoreCase));

            var price = p.Price;
            var sale = p.SalePrice;
            var retail = p.RetailPrice;
            var salePrice = sale == 0f ? price : sale;
            string brandName;
            if (!brandNames.TryGetValue(p.BrandId, out brandName)) brandName = "";

            var view = new FeedProduct
            {
                ID = p.Id,
                Sku = p.Sku ?? "",
                Name = p.Name,
                Image = image,
                Category = categoryName,
                CategoryUrl = null,
                SalePrice = salePrice,
                SalePriceStr = Numbers.FmtFloat(salePrice),
                RetailPriceStr = retail == 0f ? "" : "$" + Numbers.FmtFloat(retail),
                PriceStr = price == 0f ? "" : "$" + Numbers.FmtFloat(price),
                MonthlyPrice = null,
                DetailsUrl = p.DetailsUrl ?? "",
                Height = p.Height ?? 0f,
                Width = p.Width ?? 0f,
                Depth = p.Depth ?? 0f,
                Weight = p.Weight ?? 0f,
                // formatted once from the product's own values, before Dimensions/weight overrides run (the client uses them as slider labels)
                HeightStr = Numbers.FmtFloat(p.Height ?? 0f),
                WidthStr = Numbers.FmtFloat(p.Width ?? 0f),
                DepthStr = Numbers.FmtFloat(p.Depth ?? 0f),
                WeightStr = Numbers.FmtFloat(p.Weight ?? 0f),
                BrandID = p.BrandId,
                BrandName = brandName,
                Dimensions = null,
                MaxPriceStr = null,
                MinPriceStr = null,
                Inventory_level = p.InventoryLevel,
                Inventory_warning_level = p.InventoryWarningLevel,
                Inventory_tracking = p.InventoryTracking,
                IsFeatured = p.IsFeatured,
                SortOrder = p.SortOrder,
                TotalSold = p.TotalSold,
            };

            if (!settings.DontAddCatsToFilter)
            {
                var name = string.IsNullOrEmpty(catName) ? categoryName : catName;
                if (!string.IsNullOrEmpty(name)) view.CustomField.Add(new FeedField { Name = "Category", Value = name, ID = 0 });
            }

            if (brandName != "") view.CustomField.Add(new FeedField { Name = "Brand", Value = brandName, ID = p.BrandId });

            // Options become facets only when the store has no whitelist: with one, every option is skipped. Reproduced as is.
            if (settings.IncludeOptions && filterList.Count == 0)
            {
                foreach (var option in p.Options ?? new List<CatalogOption>())
                {
                    if (string.IsNullOrEmpty(option.DisplayName)) continue;
                    foreach (var label in option.Labels ?? new List<string>())
                    {
                        if (label != null) view.CustomField.Add(new FeedField { Name = option.DisplayName, Value = label, ID = 0 });
                    }
                }
            }

            foreach (var field in p.CustomFields ?? new List<CatalogField>())
            {
                if (field == null || field.Name == null) continue;
                if (filterList.Count > 0 && !inFilterList(field.Name)) continue;

                var lower = field.Name.ToLowerInvariant();
                var value = field.Value;
                if (lower == "style" || lower == "color" || lower == "stock")
                {
                    view.CustomField.Add(new FeedField { Name = field.Name, Value = value, ID = 0 });
                }
                else if (Dimensions.FieldNames.Contains(lower))
                {
                    view.Dimensions = value;
                    Dimensions.Apply(view, value);
                }
                else if (lower == "weight")
                {
                    // "10 lbs", "10 lbs.", with stray non-ASCII characters
                    var text = value ?? "";
                    var first = Numbers.ParseFloatLike(text.Replace(" lbs", ""));
                    var asciiOnly = new string(text.Where(c => c <= '\u007F').ToArray());
                    var parsed = first ?? Numbers.ParseFloatLike(asciiOnly.Replace(" lbs.", ""));
                    if (parsed > 0 && (view.Weight ?? 0f) == 0f) view.Weight = (float)parsed.Value;
                }
                else if (lower == "monthly price")
                {
                    var text = value ?? "";
                    var m = Numbers.ParseFloatLike(text.Replace("$", ""));
                    view.MonthlyPrice = value;
                    if (m.HasValue)
                    {
                        view.SalePrice = (float)m.Value;
                        view.SalePriceStr = value;
                    }
                }
                else
                {
                    view.CustomField.Add(new FeedField { Name = field.Name, Value = value, ID = 0 });
                }
            }

            return view;
        }

        // ---------- category tree ----------

        /// <summary>Every category below <paramref name="category"/> by parent id, in address order. Safe against cycles.</summary>
        public static IList<CatalogCategory> Descendants(CatalogCategory category, IList<CatalogCategory> categories)
        {
            var children = categories.Where(c => c.ParentId.HasValue).ToLookup(c => c.ParentId.Value);
            var result = new List<CatalogCategory>();
            var seen = new HashSet<int> { category.Id };
            var queue = new Queue<int>();
            queue.Enqueue(category.Id);
            while (queue.Count > 0)
            {
                foreach (var child in children[queue.Dequeue()])
                {
                    if (!seen.Add(child.Id)) continue;
                    result.Add(child);
                    queue.Enqueue(child.Id);
                }
            }
            return result.OrderBy(c => NormalizePath(c.Path), StringComparer.Ordinal).ThenBy(c => c.Id).ToList();
        }

        // ---------- category file ----------

        /// <summary>
        /// The file of one category: its own products and, unless the store switched that off, those of every category below it
        /// (by the category tree, not by the start of the address). A product of several subcategories is there once.
        /// <c>ProductIds</c> are positions in <c>ProductsView</c> assigned after a product was accepted, so a dropped product can
        /// never shift or orphan the references of the products after it.
        /// </summary>
        /// <param name="productsOf">Visible products attached directly to a category.</param>
        public CategoryFeed BuildCategory(CatalogCategory category, IList<CatalogCategory> categories, Func<int, IList<CatalogProduct>> productsOf, DateTime now)
        {
            var url = (category.Path ?? "").ToLowerInvariant();
            var scope = new List<CatalogCategory> { category };
            if (!settings.DontLoadProductsFromSubCats) scope.AddRange(Descendants(category, categories));

            var merged = new List<CatalogProduct>();
            var collectedFrom = new Dictionary<int, int>(); // product -> the first category of the scope it was collected from
            foreach (var c in scope)
            {
                foreach (var p in productsOf(c.Id) ?? new List<CatalogProduct>())
                {
                    if (p == null || collectedFrom.ContainsKey(p.Id)) continue;
                    collectedFrom[p.Id] = c.Id;
                    merged.Add(p);
                }
            }

            // the subcategory tree for the client's Category facet: only when that facet is on and subcategory products are in the file
            var tree = !settings.DontAddCatsToFilter && !settings.DontLoadProductsFromSubCats;
            var scopeIds = new HashSet<int>(scope.Select(c => c.Id));

            var facets = new List<Facet>();
            var facetIndex = new Dictionary<string, Facet>(StringComparer.Ordinal);
            var valueIndex = new Dictionary<Facet, Dictionary<string, FacetValue>>();
            Func<string, Facet> facetFor = name =>
            {
                Facet f;
                if (!facetIndex.TryGetValue(name, out f))
                {
                    f = new Facet { CustomFieldName = name };
                    facetIndex[name] = f;
                    valueIndex[f] = new Dictionary<string, FacetValue>(StringComparer.Ordinal);
                    facets.Add(f);
                }
                return f;
            };
            // Category and Brand first, then the custom fields as they appear.
            facetFor("Category");
            facetFor("Brand");

            var feed = new CategoryFeed { CategoryName = category.Name, CategoryUrl = url, Updated = now.ToString("M/d/yyyy h:mm:ss tt", CultureInfo.InvariantCulture) };
            if (tree)
            {
                // Descendants walks down from this category, so every entry's parent is this category or an earlier entry
                feed.Subcategories = scope.Skip(1).Select(c => new FeedSubcategory
                {
                    Id = c.Id,
                    ParentId = c.ParentId ?? category.Id,
                    Name = c.Name,
                    Path = string.IsNullOrWhiteSpace(c.Path) ? null : c.Path.ToLowerInvariant(),
                    SortOrder = c.SortOrder,
                }).ToList();
            }
            var seenSku = new HashSet<string>(StringComparer.Ordinal);

            foreach (var p in merged)
            {
                var view = MapProduct(p, category.Name, ResolveCatName(p, category, scope));
                if (view == null) continue;

                // The first product with a given SKU wins. An empty SKU is not a key: such products stay (the client finds their card by name).
                if (view.Sku != "")
                {
                    if (!seenSku.Add(view.Sku)) continue;
                }
                else if (!withoutSku.ContainsKey(p.Id))
                {
                    withoutSku[p.Id] = new ProductWithoutSku { Id = p.Id, Name = p.Name };
                }

                var position = feed.ProductsView.Count;
                view.CategoryUrl = url;
                if (tree)
                {
                    // its own categories inside this file; when the catalog lists none of them, the category it was collected from
                    var own = (p.CategoryIds ?? new int[0]).Where(scopeIds.Contains).Distinct().ToArray();
                    view.CategoryIds = own.Length > 0 ? own : new[] { collectedFrom[p.Id] };
                }
                feed.ProductsView.Add(view);

                foreach (var field in view.CustomField)
                {
                    if (string.IsNullOrEmpty(field.Value)) continue;
                    var facet = facetFor(field.Name);
                    var key = field.Value.ToLowerInvariant();
                    var values = valueIndex[facet];
                    FacetValue value;
                    if (!values.TryGetValue(key, out value))
                    {
                        value = new FacetValue { Name = field.Value };
                        values[key] = value;
                        facet.CastomFields.Add(value);
                    }
                    if (value.ProductIds.Count == 0 || value.ProductIds[value.ProductIds.Count - 1] != position) value.ProductIds.Add(position);
                }
            }

            var order = StringComparer.Create(En, false);
            foreach (var f in facets) f.CastomFields = f.CastomFields.OrderBy(v => v.Name, order).ToList();
            feed.CustomFilds = facets;
            return feed;
        }

        /// <summary>
        /// Which category name the "Category" facet carries for a product: the category itself when the product sits there,
        /// otherwise the first category of the subtree it sits in, in address order.
        /// </summary>
        private static string ResolveCatName(CatalogProduct p, CatalogCategory category, IList<CatalogCategory> scope)
        {
            var own = new HashSet<int>(p.CategoryIds ?? new int[0]);
            if (own.Contains(category.Id)) return category.Name;
            var candidate = scope.Where(c => own.Contains(c.Id))
                .OrderBy(c => NormalizePath(c.Path), StringComparer.Ordinal).ThenBy(c => c.Id).FirstOrDefault();
            return candidate != null ? candidate.Name : category.Name;
        }

        // ---------- all products ----------

        /// <summary>
        /// Every product of the given category files once, in the product format of those files: walk the files in order, the first one
        /// that holds a product decides its <c>CategoryUrl</c>. Pass every built category, otherwise products that live only in a
        /// missing one are missing from search.
        /// </summary>
        public static List<FeedProduct> BuildAllProducts(IEnumerable<CategoryFeed> feeds)
        {
            var seen = new HashSet<int>();
            var all = new List<FeedProduct>();
            foreach (var feed in feeds)
            {
                foreach (var product in feed.ProductsView)
                {
                    if (seen.Add(product.ID)) all.Add(product);
                }
            }
            return all;
        }
    }
}
