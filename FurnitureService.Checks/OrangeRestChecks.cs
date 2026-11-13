using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using BigCommerceAPI.Data;
using FurnitureFeed;
using FurnitureService.Filter;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace FurnitureService.Checks
{
    /// <summary>
    /// FeedMapper on saved REST answers of orange5 (Data/orange5-rest): the check data holds no secrets, and the products come out with the
    /// values the generator published for them (adapter fixture orange5-products.feed.json, the reference the adapter was compared with).
    /// </summary>
    internal static class OrangeRestChecks
    {
        private static readonly DateTime Now = new DateTime(2026, 11, 12, 10, 0, 0);

        internal sealed class Saved
        {
            public List<CatalogCategory> Categories;
            public List<CatalogBrand> Brands;
            public Dictionary<int, List<CatalogProduct>> Products;
            public string[] Targets;
            public string Folder;

            public CatalogCategory ByPath(string path)
            {
                return Categories.First(c => FeedMapper.NormalizePath(c.Path) == path);
            }

            public CategoryFeed Build(string path, MapperSettings settings, FeedMapper mapper = null)
            {
                mapper = mapper ?? new FeedMapper(settings, Brands);
                return mapper.BuildCategory(ByPath(path), Categories, id => Products.ContainsKey(id) ? Products[id] : new List<CatalogProduct>(), Now);
            }
        }

        internal static Saved Load()
        {
            var folder = RepoPaths.Find("FurnitureService.Checks", "Data", "orange5-rest");
            if (folder == null) return null;
            var saved = new Saved { Folder = folder };
            saved.Categories = JArray.Parse(File.ReadAllText(Path.Combine(folder, "categories.json"))).Select(c => new CatalogCategory
            {
                Id = (int)c["id"], ParentId = (int)c["parent_id"] > 0 ? (int)c["parent_id"] : (int?)null, Name = (string)c["name"],
                Path = c["custom_url"] == null || c["custom_url"].Type == JTokenType.Null ? null : (string)c["custom_url"]["url"],
            }).ToList();
            saved.Brands = JArray.Parse(File.ReadAllText(Path.Combine(folder, "brands.json"))).Select(b => new CatalogBrand { Id = (int)b["id"], Name = (string)b["name"] }).ToList();
            var products = JObject.Parse(File.ReadAllText(Path.Combine(folder, "products.json")));
            saved.Targets = products["targets"].Select(t => (string)t).ToArray();
            saved.Products = new Dictionary<int, List<CatalogProduct>>();
            foreach (var entry in (JObject)products["products"])
            {
                saved.Products[int.Parse(entry.Key)] = ((JArray)entry.Value)
                    .Select(row => RestCatalogSource.Convert(JsonConvert.DeserializeObject<ProductReturnByCategory>(row.ToString()))).ToList();
            }
            return saved;
        }

        /// <summary>The saved answers as a catalog: what the generator reads, without the network.</summary>
        internal sealed class SavedCatalog : ICatalogSource
        {
            private readonly Saved saved;
            public SavedCatalog(Saved saved) { this.saved = saved; }
            public IList<CatalogCategory> GetCategories() { return saved.Categories; }
            public IList<CatalogBrand> GetBrands() { return saved.Brands; }
            public ISet<int> GetSellableProductIds() { return null; }
            public IList<CatalogProduct> GetProducts(int categoryId) { return saved.Products.ContainsKey(categoryId) ? saved.Products[categoryId] : new List<CatalogProduct>(); }
        }

        /// <summary>
        /// Parity run (files-only-filters 2.4): with FEED_PARITY_OUT set, the generator builds orange5's saved categories into that folder
        /// (feeds/index.json and the build folder), with orange5's switches (the defaults: the files it publishes today have Category facets and merged subcategories; the XML in the repository is out of date); GraphqlAdapter/tools/parity-generator.mjs
        /// then compares those files with what the adapter builds from Storefront GraphQL. Nothing is compared here.
        /// </summary>
        private static void WriteParityFiles(Saved saved)
        {
            var output = Environment.GetEnvironmentVariable("FEED_PARITY_OUT");
            if (string.IsNullOrEmpty(output)) return;
            var setting = new FurnitureCommon.BigcommerceSetting { SettingsId = Guid.NewGuid(), StoreId = "v6qnks6i43", Name = "Orange5", LegacyFiles = false, LastSync = DateTime.Now };
            var report = FeedJob.Run(setting, new FeedTarget { Source = new SavedCatalog(saved), Store = new LocalFeedStore(output) });
            Console.WriteLine("parity files: " + (report.Ok ? "ok" : "NOT ok " + report.Error) + ", " + report.CategoryFiles + " category files, " + report.Products + " products -> " + output
                + " (orange5's switches as in production: Category facet on, subcategory products merged, a named store so no option facets)");
        }

        public static void Run(Action<string, bool> check)
        {
            var saved = Load();
            if (saved == null) { Console.WriteLine("SKIP orange5 REST checks (Data/orange5-rest not found)"); return; }
            WriteParityFiles(saved);

            // ---- 1.4: files exist for the five categories and carry no secrets ----
            check("orange5 data: the five target categories and their subtrees are saved",
                saved.Targets.Length == 5 && saved.Targets.All(t => saved.Categories.Any(c => FeedMapper.NormalizePath(c.Path) == t))
                && saved.Targets.Contains("/bedroom/bedroom-sets/king") && saved.Targets.Contains("/living-room")
                && saved.Targets.All(t => FeedMapper.Descendants(saved.ByPath(t), saved.Categories).Concat(new[] { saved.ByPath(t) }).All(c => saved.Products.ContainsKey(c.Id))));
            var texts = Directory.GetFiles(saved.Folder, "*.json").Select(File.ReadAllText).ToList();
            check("orange5 data: no WebDAV address, login or credential words in the files",
                texts.All(t => !Regex.IsMatch(t, @"webdav|/dav/|access_token|x-auth-token|password|digest", RegexOptions.IgnoreCase)));
            var secrets = StoreSecrets();
            check("orange5 data: no access token of any store in the repository's store files appears in the data (" + secrets.Count + " tokens compared)",
                texts.All(t => secrets.All(s => !t.Contains(s))));

            // ---- 1.5: the products come out as the generator published them ----
            var feed = saved.Build("/living-room", new MapperSettings());
            var published = JArray.Parse(File.ReadAllText(RepoPaths.Find("FurnitureFilter", "GraphqlAdapter", "test", "fixtures", "orange5-products.feed.json")));
            var ours = feed.ProductsView.ToDictionary(p => p.ID);
            var missing = published.Count(p => !ours.ContainsKey((int)p["ID"]));
            var diffs = new List<string>();
            foreach (var p in published)
            {
                FeedProduct mine;
                if (!ours.TryGetValue((int)p["ID"], out mine)) continue;
                Func<string, bool> same = key => (string)p[key] == (string)typeof(FeedProduct).GetProperty(key).GetValue(mine);
                foreach (var key in new[] { "Sku", "Name", "DetailsUrl", "BrandName", "SalePriceStr", "PriceStr", "RetailPriceStr", "WidthStr", "HeightStr", "DepthStr", "WeightStr" })
                {
                    if (!same(key)) diffs.Add(p["ID"] + " " + key + ": " + (string)p[key] + " <> " + typeof(FeedProduct).GetProperty(key).GetValue(mine));
                }
                if ((int)p["BrandID"] != mine.BrandID) diffs.Add(p["ID"] + " BrandID");
                foreach (var key in new[] { "SalePrice", "Width", "Height", "Depth", "Weight" })
                {
                    var a = (float)(double)p[key]; var b = (float)(typeof(FeedProduct).GetProperty(key).GetValue(mine) ?? 0f);
                    if (a != b) diffs.Add(p["ID"] + " " + key + ": " + a + " <> " + b);
                }
                if (ImageKey((string)p["Image"]) != ImageKey(mine.Image)) diffs.Add(p["ID"] + " Image");
                Func<IEnumerable<FeedField>, string> facts = list => string.Join("|", list.Where(c => !string.IsNullOrEmpty(c.Value) && c.Name != "Category").Select(c => c.Name + "=" + c.Value).OrderBy(x => x, StringComparer.Ordinal));
                var theirFacts = facts(p["CustomField"].Select(c => new FeedField { Name = (string)c["Name"], Value = (string)c["Value"] }));
                if (theirFacts != facts(mine.CustomField)) diffs.Add(p["ID"] + " facets: " + theirFacts + " <> " + facts(mine.CustomField));
            }
            foreach (var d in diffs.Take(8)) Console.WriteLine("     diff " + d);
            check("orange5 products: the 80 published products of /living-room are all in the feed built from REST", missing == 0);
            check("orange5 products: their fields and facet values equal the published ones (" + diffs.Count + " differences)", diffs.Count == 0);
        }

        private static string ImageKey(string url)
        {
            var m = Regex.Match(url ?? "", @"/products/(\d+)/(?:images/)?(\d+)/");
            return m.Success ? m.Groups[1].Value + "/" + m.Groups[2].Value : url;
        }

        /// <summary>Every access token and WebDAV token in the repository's store files (never printed).</summary>
        private static List<string> StoreSecrets()
        {
            var secrets = new List<string>();
            var folder = RepoPaths.Find("FurnitureService", "BigcommerceSettiing");
            if (folder == null) return secrets;
            foreach (var file in Directory.GetFiles(folder, "*.xml"))
            {
                try
                {
                    foreach (var tag in new[] { "AccessToken", "WebDavToken", "WebDavUser", "WebDavPath" })
                    {
                        secrets.AddRange(XDocument.Load(file).Descendants(tag).Select(e => (string)e).Where(v => !string.IsNullOrWhiteSpace(v) && v.Length >= 8));
                    }
                }
                catch { }
            }
            return secrets.Distinct().ToList();
        }
    }
}
