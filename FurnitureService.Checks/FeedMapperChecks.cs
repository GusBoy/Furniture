using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FurnitureFeed;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace FurnitureService.Checks
{
    internal static class RepoPaths
    {
        /// <summary>A file of the repository, found by walking up from the checks' output folder; null when absent.</summary>
        public static string Find(params string[] parts)
        {
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null)
            {
                var candidate = Path.Combine(new[] { dir.FullName }.Concat(parts).ToArray());
                if (File.Exists(candidate) || Directory.Exists(candidate)) return candidate;
                dir = dir.Parent;
            }
            return null;
        }
    }

    /// <summary>FeedMapper on data (no network, no files written): the field rules of the reference and the file rules of the spec.</summary>
    internal static class FeedMapperChecks
    {
        private static readonly DateTime Now = new DateTime(2026, 11, 10, 7, 27, 35);

        internal static CatalogProduct Product(int id, string name, string sku, params int[] categories)
        {
            return new CatalogProduct
            {
                Id = id, Name = name, Sku = sku, Price = 100f, ImageUrl = "https://cdn.example.test/p/" + id + ".jpg",
                DetailsUrl = "/" + name.ToLower().Replace(' ', '-') + "/", CategoryIds = categories,
            };
        }

        internal static CatalogCategory Cat(int id, int? parent, string name, string path)
        {
            return new CatalogCategory { Id = id, ParentId = parent, Name = name, Path = path };
        }

        private static CatalogField Field(string name, string value)
        {
            return new CatalogField { Name = name, Value = value };
        }

        private static CategoryFeed Build(FeedMapper mapper, CatalogCategory category, IList<CatalogCategory> all, params CatalogProduct[] products)
        {
            return mapper.BuildCategory(category, all, id => products.Where(p => p.CategoryIds.Contains(id)).ToList(), Now);
        }

        /// <summary>Every facet reference points at a product of the same file that has that value.</summary>
        internal static int BadReferences(CategoryFeed feed)
        {
            var bad = 0;
            foreach (var facet in feed.CustomFilds)
            {
                foreach (var value in facet.CastomFields)
                {
                    foreach (var position in value.ProductIds)
                    {
                        if (position < 0 || position >= feed.ProductsView.Count) { bad++; continue; }
                        var p = feed.ProductsView[position];
                        if (!p.CustomField.Any(c => c.Name == facet.CustomFieldName && string.Equals(c.Value, value.Name, StringComparison.OrdinalIgnoreCase))) bad++;
                    }
                }
            }
            return bad;
        }

        public static void Run(Action<string, bool> check)
        {
            Fields(check);
            Fixtures(check);
            Categories(check);
            Tree(check);
            AllProducts(check);
        }

        // ---- 1.5 product fields ----
        private static void Fields(Action<string, bool> check)
        {
            check("numbers: float formatting matches float.ToString()",
                Numbers.FmtFloat(879.99f) == "879.99" && Numbers.FmtFloat(41f) == "41" && Numbers.FmtFloat(0f) == "0" && Numbers.FmtFloat(30.5f) == "30.5");
            check("numbers: parse fails where float.Parse throws, accepts thousands commas",
                Numbers.ParseFloatLike(" 30 ") == 30 && Numbers.ParseFloatLike("1,299.50") == 1299.5 && Numbers.ParseFloatLike("10.") == 10
                && new[] { "", "  ", "30-45", "abc", "30in", null }.All(s => Numbers.ParseFloatLike(s) == null));

            var mapper = new FeedMapper(new MapperSettings(), new[] { new CatalogBrand { Id = 7, Name = "Acme" } });
            var p = Product(1, "Bed", "SKU-1", 10);
            p.Price = 879.99f; p.RetailPrice = 999f; p.BrandId = 7; p.Width = 30.5f;
            p.Options.Add(new CatalogOption { DisplayName = "Size", Labels = { "King", "Queen" } });
            p.CustomFields.Add(Field("Color", "Red"));
            p.CustomFields.Add(Field("Material", "Oak"));
            p.CustomFields.Add(Field("Dimensions", "40W x 20D x 30H"));
            p.CustomFields.Add(Field("Weight", "99 lbs"));
            var v = mapper.MapProduct(p, "Beds", "Beds");
            check("fields: prices, strings, brand, details address",
                v.SalePrice == 879.99f && v.SalePriceStr == "879.99" && v.PriceStr == "$879.99" && v.RetailPriceStr == "$999"
                && v.BrandName == "Acme" && v.BrandID == 7 && v.DetailsUrl == "/bed/" && v.Sku == "SKU-1" && v.Category == "Beds");
            check("fields: the *Str values come from the product's own numbers, before Dimensions override",
                v.WidthStr == "30.5" && v.Width == 40f && v.Depth == 20f && v.Height == 30f && v.Dimensions == "40W x 20D x 30H");
            check("fields: weight custom field fills an empty weight only, WeightStr stays", v.Weight == 99f && v.WeightStr == "0");
            check("fields: facet values - Category, Brand, options, custom fields; dimensions and weight are not facets",
                string.Join("|", v.CustomField.Select(c => c.Name + "=" + c.Value)) == "Category=Beds|Brand=Acme|Size=King|Size=Queen|Color=Red|Material=Oak");

            var heavy = Product(2, "Chair", "SKU-2", 10); heavy.Weight = 50f; heavy.CustomFields.Add(Field("weight", "99 lbs"));
            check("fields: the product's own weight wins", mapper.MapProduct(heavy, "Beds", "Beds").Weight == 50f);

            var onSale = Product(3, "Sofa", "SKU-3", 10); onSale.Price = 100f; onSale.SalePrice = 80f;
            check("fields: sale price replaces the price when set", mapper.MapProduct(onSale, "Beds", "Beds").SalePriceStr == "80");

            var noImage = Product(4, "Ghost", "SKU-4", 10); noImage.ImageUrl = null;
            check("fields: a product without a picture is dropped", mapper.MapProduct(noImage, "Beds", "Beds") == null);
            var placeholder = new FeedMapper(new MapperSettings { PlaceholderImage = "https://own.example.test/none.gif" }, null);
            check("fields: the placeholder comes from the settings, not from code", placeholder.MapProduct(noImage, "Beds", "Beds").Image == "https://own.example.test/none.gif");
            var noName = Product(5, "x", "SKU-5", 10); noName.Name = null;
            check("fields: a product without a name is dropped", mapper.MapProduct(noName, "Beds", "Beds") == null);

            var listed = new FeedMapper(new MapperSettings { FilterList = new List<string> { "color" } }, null);
            var w = listed.MapProduct(p, "Beds", "Beds");
            check("fields: with a whitelist only listed custom fields count and options are left out",
                string.Join("|", w.CustomField.Select(c => c.Name)) == "Category|Color" && w.Width == 30.5f);

            var noCats = new FeedMapper(new MapperSettings { DontAddCatsToFilter = true }, null);
            check("fields: DontAddCatsToFilter leaves out the Category value", noCats.MapProduct(p, "Beds", "Beds").CustomField.All(c => c.Name != "Category"));

            var bad = Product(6, "Odd", "SKU-6", 10);
            bad.CustomFields.Add(Field("Weight", "heavy")); bad.CustomFields.Add(Field("Monthly Price", "call us"));
            var o = mapper.MapProduct(bad, "Beds", "Beds");
            check("fields: unparsable weight and monthly price keep the product and its own values", o != null && o.Weight == 0f && o.SalePriceStr == "100" && o.MonthlyPrice == "call us");
        }

        // ---- 1.5 saved real values (adapter fixtures) ----
        private static void Fixtures(Action<string, bool> check)
        {
            var dims = RepoPaths.Find("FurnitureFilter", "GraphqlAdapter", "test", "fixtures", "dimensions.json");
            var money = RepoPaths.Find("FurnitureFilter", "GraphqlAdapter", "test", "fixtures", "monthly-price.json");
            if (dims == null || money == null) { Console.WriteLine("SKIP fixture checks (adapter fixtures not found)"); return; }

            var mapper = new FeedMapper(new MapperSettings(), null);
            var cases = (JArray)JObject.Parse(File.ReadAllText(dims))["cases"];
            var allSame = true; var standard = 0;
            foreach (var c in cases)
            {
                var raw = (string)c["raw"];
                var p = Product(1, "Dim", "S", 10);
                p.Width = (float)c["Width"]; p.Height = (float)c["Height"]; p.Depth = (float)c["Depth"];
                p.CustomFields.Add(Field("Dimensions", raw));
                var v = mapper.MapProduct(p, "C", "C");
                // the feed value came from the product's own value and this text: applying the text on top must not change it
                allSame &= v.Width == p.Width && v.Height == p.Height && v.Depth == p.Depth;
                if (System.Text.RegularExpressions.Regex.IsMatch(raw, @"^\d+(\.\d+)?W x \d+(\.\d+)?H x \d+(\.\d+)?D\.?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                {
                    standard++;
                    var q = Product(2, "Dim", "S", 10);
                    q.CustomFields.Add(Field("Dimensions", raw));
                    var r = mapper.MapProduct(q, "C", "C");
                    allSame &= r.Width == (float)c["Width"] && r.Height == (float)c["Height"] && r.Depth == (float)c["Depth"];
                }
            }
            check("fixtures: " + cases.Count + " real Hilton dimension texts give the published sizes (" + standard + " standard shapes recovered from nothing)", allSame && standard >= 2);

            var prices = (JArray)JObject.Parse(File.ReadAllText(money))["cases"];
            var ok = true;
            foreach (var c in prices)
            {
                var p = Product(1, "Rent", "S", 10);
                p.Price = 35f;
                p.CustomFields.Add(Field("monthly price", (string)c["raw"]));
                var v = mapper.MapProduct(p, "C", "C");
                ok &= v.SalePrice == (float)c["SalePrice"] && v.SalePriceStr == (string)c["SalePriceStr"] && v.PriceStr == (string)c["PriceStr"] && v.RetailPriceStr == (string)c["RetailPriceStr"];
            }
            check("fixtures: " + prices.Count + " real bcirents monthly prices give the published prices", ok);
        }

        // ---- 1.6 category files ----
        private static void Categories(Action<string, bool> check)
        {
            var mapper = new FeedMapper(new MapperSettings(), null);
            var bedroom = Cat(1, null, "Bedroom", "/Bedroom/");
            var beds = Cat(2, 1, "Beds", "/bedroom/beds/");
            var sofas = Cat(3, null, "Sofas", "/sofas/");
            var twoSeat = Cat(4, null, "2 Seat Sofas", "/2-seat-sofas/");
            var all = new List<CatalogCategory> { bedroom, beds, sofas, twoSeat };

            // first product has no picture and is dropped; the second has colour Red
            var dropped = Product(1, "No picture", "A", 1); dropped.ImageUrl = "";
            dropped.CustomFields.Add(Field("Color", "Red"));
            var second = Product(2, "Red bed", "B", 1); second.CustomFields.Add(Field("Color", "Red"));
            var third = Product(3, "Blue bed", "C", 1); third.CustomFields.Add(Field("Color", "Blue"));
            var feed = Build(mapper, bedroom, all, dropped, second, third);
            var red = feed.CustomFilds.First(f => f.CustomFieldName == "Color").CastomFields.First(v => v.Name == "Red");
            check("category: a dropped first product - the value points at the right position", red.ProductIds.SequenceEqual(new[] { 0 }) && feed.ProductsView[0].ID == 2);
            check("category: no facet reference is out of range or points at another product", BadReferences(feed) == 0);

            var duplicate = Product(4, "Red bed again", "B", 1); duplicate.CustomFields.Add(Field("Color", "Red"));
            var withDuplicate = Build(mapper, bedroom, all, second, duplicate, third);
            check("category: a repeated SKU is dropped, later references stay right", withDuplicate.ProductsView.Count == 2 && BadReferences(withDuplicate) == 0
                && withDuplicate.CustomFilds.First(f => f.CustomFieldName == "Color").CastomFields.First(v => v.Name == "Blue").ProductIds.SequenceEqual(new[] { 1 }));

            var s1 = Product(10, "Sofa", "S1", 3);
            var t1 = Product(11, "Loveseat", "T1", 4);
            var inSofas = Build(mapper, sofas, all, s1, t1);
            check("category: /2-seat-sofas/ does not land in /sofas/ (no tree link, only the same digit)", inSofas.ProductsView.Select(x => x.ID).SequenceEqual(new[] { 10 }));

            var bedA = Product(20, "Bed A", "BA", 2);
            var both = Product(21, "Bed in both", "BB", 1, 2);
            var nested = Build(mapper, bedroom, all, both, bedA);
            check("category: a subcategory product is in the parent once", nested.ProductsView.Count(x => x.ID == 21) == 1 && nested.ProductsView.Count == 2);
            check("category: the parent names the file by its lower-case address", nested.CategoryUrl == "/bedroom/" && nested.ProductsView.All(x => x.CategoryUrl == "/bedroom/"));
            var catFacet = nested.CustomFilds.First(f => f.CustomFieldName == "Category").CastomFields;
            check("category: Category facet - the category itself when the product sits there, else its subcategory",
                catFacet.Any(v => v.Name == "Bedroom") && catFacet.Any(v => v.Name == "Beds"));

            var direct = new FeedMapper(new MapperSettings { DontLoadProductsFromSubCats = true }, null);
            var onlyOwn = Build(direct, bedroom, all, both, bedA);
            check("category: DontLoadProductsFromSubCats keeps only the category's own products", onlyOwn.ProductsView.Select(x => x.ID).SequenceEqual(new[] { 21 }));

            var cyclic = new List<CatalogCategory> { Cat(1, 2, "A", "/a/"), Cat(2, 1, "B", "/b/") };
            check("category: a cycle in the tree does not hang", FeedMapper.Descendants(cyclic[0], cyclic).Count == 1);

            var order = Build(mapper, bedroom, all, bedA, both);
            check("category: Category and Brand facets come first, values sorted by name",
                order.CustomFilds[0].CustomFieldName == "Category" && order.CustomFilds[1].CustomFieldName == "Brand"
                && order.CustomFilds[0].CastomFields.Select(v => v.Name).SequenceEqual(new[] { "Bedroom", "Beds" }));
            check("category: file shape of the old client (Products and Filters empty lists, Updated in en-US)",
                order.Products.Count == 0 && order.Filters.Count == 0 && order.Updated == "11/10/2026 7:27:35 AM" && order.CategoryName == "Bedroom");
            var json = JObject.Parse(JsonConvert.SerializeObject(order));
            check("category: serialized names are those the client reads",
                json["ProductsView"] != null && json["CustomFilds"][0]["CastomFields"] != null && json["ProductsView"][0]["CustomField"] != null && json["ProductsView"][0]["ID"] != null);
        }

        // ---- subcategory tree (filter-panel-search-and-tree, spec filter-feed-generation) ----
        private static void Tree(Action<string, bool> check)
        {
            var mapper = new FeedMapper(new MapperSettings(), null);
            var furniture = Cat(1, null, "Furniture", "/furniture/");
            var bedroom = Cat(2, 1, "Bedroom", "/Furniture/Bedroom/"); bedroom.SortOrder = 2;
            var beds = Cat(3, 2, "Beds", "/furniture/bedroom/beds/");
            var king = Cat(4, 3, "King Beds", "/furniture/bedroom/beds/king/"); king.SortOrder = 7;
            var dining = Cat(5, 1, "Dining", null); dining.SortOrder = 1;
            var sale = Cat(99, null, "Sale", "/sale/");
            // a hidden category is not in the list at all (the source drops it), so its visible child hangs from nothing we know
            var underHidden = Cat(7, 6, "Under hidden", "/furniture/hidden/child/");
            var all = new List<CatalogCategory> { furniture, bedroom, beds, king, dining, sale, underHidden };

            var kingBed = Product(30, "King bed", "K1", 4, 99);
            var bench = Product(31, "Bench", "B1", 2, 5);
            var table = Product(32, "Table", "T1", 5);
            var feed = Build(mapper, furniture, all, kingBed, bench, table);
            var subs = feed.Subcategories ?? new List<FeedSubcategory>();
            Func<int, FeedSubcategory> sub = id => subs.FirstOrDefault(s => s.Id == id);
            check("tree: the file lists every subcategory at any depth", subs.Select(s => s.Id).OrderBy(i => i).SequenceEqual(new[] { 2, 3, 4, 5 }));
            check("tree: each entry names its parent, a direct child the file's category",
                sub(2)?.ParentId == 1 && sub(3)?.ParentId == 2 && sub(4)?.ParentId == 3 && sub(5)?.ParentId == 1);
            check("tree: name, lower-case address (null without a page) and menu order are carried",
                sub(2)?.Name == "Bedroom" && sub(2)?.Path == "/furniture/bedroom/" && sub(5)?.Path == null && sub(4)?.SortOrder == 7 && sub(5)?.SortOrder == 1);
            check("tree: a child of a hidden category is not listed", sub(7) == null);

            Func<CategoryFeed, int, int[]> idsOf = (f, id) => f.ProductsView.First(x => x.ID == id).CategoryIds ?? new int[0];
            check("tree: a product carries its categories inside the file only (Sale is outside Furniture)", idsOf(feed, 30).SequenceEqual(new[] { 4 }));
            check("tree: a product of two subcategories carries both", idsOf(feed, 31).OrderBy(i => i).SequenceEqual(new[] { 2, 5 }));
            var bedroomFile = Build(mapper, bedroom, all, kingBed, bench, table);
            check("tree: in the Bedroom file the same product carries Bedroom only", idsOf(bedroomFile, 31).SequenceEqual(new[] { 2 }));
            check("tree: the flat Category value is the one old clients read",
                feed.ProductsView.First(x => x.ID == 30).CustomField.Any(c => c.Name == "Category" && c.Value == "King Beds")
                && feed.ProductsView.First(x => x.ID == 32).CustomField.Any(c => c.Name == "Category" && c.Value == "Dining"));

            var leaf = Build(mapper, king, all, kingBed);
            check("tree: a leaf category has an empty list", leaf.Subcategories != null && leaf.Subcategories.Count == 0 && idsOf(leaf, 30).SequenceEqual(new[] { 4 }));

            var ownOnly = Build(new FeedMapper(new MapperSettings { DontLoadProductsFromSubCats = true }, null), furniture, all, kingBed, bench, table);
            check("tree: no list and no product categories when subcategory products are off", ownOnly.Subcategories == null && ownOnly.ProductsView.All(x => x.CategoryIds == null));
            var noCats = Build(new FeedMapper(new MapperSettings { DontAddCatsToFilter = true }, null), furniture, all, kingBed, bench, table);
            check("tree: no list and no product categories when the Category facet is off", noCats.Subcategories == null && noCats.ProductsView.All(x => x.CategoryIds == null));

            var stray = Product(33, "Stray", "S1"); // the catalog lists no category for it, yet the source returned it for Dining
            var strayFile = mapper.BuildCategory(furniture, all, id => id == 5 ? new List<CatalogProduct> { stray } : new List<CatalogProduct>(), Now);
            check("tree: a product with no listed category gets the one it was collected from", idsOf(strayFile, 33).SequenceEqual(new[] { 5 }));

            var json = JObject.Parse(JsonConvert.SerializeObject(feed));
            check("tree: serialized names are those the client reads",
                json["Subcategories"]?[0]?["ParentId"] != null && json["Subcategories"][0]["SortOrder"] != null && json["ProductsView"][0]["CategoryIds"] is JArray);
        }

        // ---- 1.7 all products ----
        private static void AllProducts(Action<string, bool> check)
        {
            var mapper = new FeedMapper(new MapperSettings(), null);
            var bedroom = Cat(1, null, "Bedroom", "/bedroom/");
            var beds = Cat(2, 1, "Beds", "/bedroom/beds/");
            var all = new List<CatalogCategory> { bedroom, beds };
            var noSku = Product(1, "Nameless sku", "", 2);
            var a = Product(2, "Bed", "A", 2);
            var feeds = new[] { Build(mapper, bedroom, all, noSku, a), Build(mapper, beds, all, noSku, a) };
            var everything = FeedMapper.BuildAllProducts(feeds);
            check("all products: each product once, the first category file decides its address", everything.Count == 2 && everything.All(x => x.CategoryUrl == "/bedroom/"));
            check("all products: a product without a SKU is in the file and in the report",
                everything.Any(x => x.ID == 1) && mapper.ProductsWithoutSku.Count == 1 && mapper.ProductsWithoutSku[0].Id == 1);
        }
    }
}
