using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BigCommerceAPI;
using FurnitureCommon;
using FurnitureFeed;
using FurnitureService.Filter;
using Newtonsoft.Json.Linq;

namespace FurnitureService.Checks
{
    /// <summary>FeedJob and FeedRunner: a store from catalog to files, and several stores in one run.</summary>
    internal static class FeedJobChecks
    {
        /// <summary>A catalog in memory; categories listed in <see cref="Broken"/> fail like a page that never answers.</summary>
        private sealed class FakeCatalog : ICatalogSource
        {
            public List<CatalogCategory> Categories = new List<CatalogCategory>();
            public Dictionary<int, List<CatalogProduct>> Products = new Dictionary<int, List<CatalogProduct>>();
            public HashSet<int> Broken = new HashSet<int>();
            public bool Unreachable;
            public HashSet<int> Sellable; // null = the store cannot say
            public int Reads;

            public IList<CatalogCategory> GetCategories()
            {
                if (Unreachable) throw new CatalogReadException("categories: the store does not answer");
                return Categories;
            }
            public IList<CatalogBrand> GetBrands() { return new List<CatalogBrand>(); }
            public ISet<int> GetSellableProductIds() { return Sellable; }
            public IList<CatalogProduct> GetProducts(int categoryId)
            {
                Reads++;
                if (Broken.Contains(categoryId)) throw new CatalogReadException("products of category " + categoryId + ", page 1: failed after 4 attempts");
                return Products.ContainsKey(categoryId) ? Products[categoryId] : new List<CatalogProduct>();
            }
        }

        private static FakeCatalog Catalog()
        {
            var c = new FakeCatalog();
            c.Categories.AddRange(new[]
            {
                FeedMapperChecks.Cat(1, null, "Bedroom", "/bedroom/"),
                FeedMapperChecks.Cat(2, 1, "Beds", "/bedroom/beds/"),
                FeedMapperChecks.Cat(3, null, "Sofas", "/sofas/"),
                FeedMapperChecks.Cat(4, null, "Furniture", "/furniture/"),
                FeedMapperChecks.Cat(5, null, "No page", null),
            });
            c.Products[2] = new List<CatalogProduct> { FeedMapperChecks.Product(10, "Bed A", "BA", 2), FeedMapperChecks.Product(11, "Bed B", "", 2) };
            c.Products[3] = new List<CatalogProduct> { FeedMapperChecks.Product(20, "Sofa", "S1", 3) };
            c.Products[4] = new List<CatalogProduct> { FeedMapperChecks.Product(30, "Thing", "T1", 4) };
            return c;
        }

        private static BigcommerceSetting Setting(string storeId, string skip = null, bool legacy = false, DateTime? lastSync = null)
        {
            return new BigcommerceSetting { SettingsId = Guid.NewGuid(), StoreId = storeId, Name = "Shop " + storeId, SkipCategories = skip, LegacyFiles = legacy, LastSync = lastSync };
        }

        private static string Temp() { return Path.Combine(Path.GetTempPath(), "feed-job-" + Guid.NewGuid().ToString("N")); }

        public static void Run(Action<string, bool> check)
        {
            var folders = new List<string>();
            Func<LocalFeedStore> store = () => { var f = Temp(); folders.Add(f); return new LocalFeedStore(f); };
            try
            {
                Single(check, store);
                Skipping(check, store);
                Channels(check, store);
                Options(check, store);
                Failing(check, store);
                Several(check, store);
                OverRest(check, store);
                CatalogCounts(check, store);
            }
            finally
            {
                foreach (var f in folders) { try { Directory.Delete(f, true); } catch { } }
            }
        }

        private static void Single(Action<string, bool> check, Func<LocalFeedStore> newStore)
        {
            var files = newStore();
            var report = FeedJob.Run(Setting("one", legacy: true), new FeedTarget { Source = Catalog(), Store = files }, () => new DateTime(2026, 11, 12, 1, 0, 0));
            var index = JObject.Parse(files.Read("feeds/index.json"));
            check("job: a store goes from catalog to files and the report says so", report.Ok && report.Error == null && report.Build == "20261112010000" && report.CategoryFiles == 4 && report.Products == 4);
            check("job: the index lists the categories that have products, in address order",
                index["categories"].Select(c => (string)c["file"]).SequenceEqual(new[] { "bedroom.json", "bedroom__beds.json", "furniture.json", "sofas.json" }));
            check("job: the parent's file holds its subcategory's products once", JObject.Parse(files.Read("feeds/" + report.Build + "/bedroom.json"))["feed"]["ProductsView"].Count() == 2);
            check("job: a category without an address is in the report as skipped, not as a file",
                report.Skipped.Count == 1 && report.Skipped[0].Name == "No page" && report.Skipped[0].Reason == "no page address");
            check("job: a product without a SKU is in the files and named in the report",
                report.ProductsWithoutSkuCount == 1 && report.ProductsWithoutSku[0].Id == 11 && report.ProductsWithoutSku[0].Name == "Bed B"
                && files.Read("feeds/" + report.Build + "/all-products.json").Contains("Bed B"));
            check("job: a store with LegacyFiles gets the old client's files as well, settings.json on its first build",
                files.Read("Category/_bedroom_.json") != null && files.Read("AllProducts/ProductsViewAll.json") != null && files.Read("Category/settings.json") != null && report.LegacyFiles);
            check("job: the report round-trips as JSON for the store's record", RunReport.FromJson(report.ToJson()).Build == report.Build && RunReport.FromJson(report.ToJson()).Products == 4);

            var without = newStore();
            FeedJob.Run(Setting("two", legacy: false), new FeedTarget { Source = Catalog(), Store = without });
            check("job: LegacyFiles off - only the new files", without.Read("feeds/index.json") != null && without.Read("Category/_bedroom_.json") == null && without.Read("AllProducts/ProductsViewAll.json") == null);

            var later = newStore();
            FeedJob.Run(Setting("three", legacy: true, lastSync: DateTime.Now.AddDays(-1)), new FeedTarget { Source = Catalog(), Store = later });
            check("job: a store that has been built before does not get settings.json again", later.Read("Category/_bedroom_.json") != null && later.Read("Category/settings.json") == null);

            var emptyStore = newStore();
            var empty = Catalog(); empty.Categories.Clear();
            var emptyReport = FeedJob.Run(Setting("empty"), new FeedTarget { Source = empty, Store = emptyStore });
            check("job: an answer with no categories publishes nothing (it must not wipe the filters)", !emptyReport.Ok && emptyReport.Error != null && emptyStore.Read("feeds/index.json") == null);
        }

        /// <summary>Task 5.7: the run counts the store's catalog for the CRM, and the service reports it to the analytics as catalog_reported.</summary>
        private static void CatalogCounts(Action<string, bool> check, Func<LocalFeedStore> newStore)
        {
            var report = FeedJob.Run(Setting("cat"), new FeedTarget { Source = Catalog(), Store = newStore() });
            check("catalog: every visible category is counted by its own products, an empty one with 0",
                report.Catalog != null && string.Join(",", report.Catalog.Select(c => c.Id + ":" + c.Name + "=" + c.Products)) == "1:Bedroom=0,2:Beds=2,3:Sofas=1,4:Furniture=1,5:No page=0");
            check("catalog: the store's size counts each product once", report.CatalogProducts == 4);
            check("catalog: the counts are not saved in the store's record", !report.ToJson().Contains("Catalog") && RunReport.FromJson(report.ToJson()).Catalog == null);

            var channels = Catalog();
            channels.Sellable = new HashSet<int> { 10, 11, 20 };
            var sellable = FeedJob.Run(Setting("cat2"), new FeedTarget { Source = channels, Store = newStore() });
            check("catalog: a product on no sales channel is not counted", sellable.CatalogProducts == 3 && sellable.Catalog.Single(c => c.Id == 4).Products == 0);

            var broken = Catalog();
            broken.Broken.Add(5);
            var partial = FeedJob.Run(Setting("cat3"), new FeedTarget { Source = broken, Store = newStore() });
            check("catalog: a category that could not be read leaves the catalog uncounted (a part would look like a smaller shop)", partial.Catalog == null);

            var body = FeedCatalogReport.Body("ABC123", report);
            check("catalog: the report goes to the analytics as catalog_reported with the counts",
                (string)body["name"] == "catalog_reported" && (string)body["store"] == "abc123" && (int)body["catalog"]["products"] == 4
                && body["catalog"]["categories"].Count() == 5 && (string)body["catalog"]["categories"][1]["name"] == "Beds" && (int)body["catalog"]["categories"][1]["products"] == 2
                && body["shop"] == null && body["user"] == null);
            check("catalog: nothing is reported for a run that did not count it", FeedCatalogReport.Body("abc123", partial) == null && FeedCatalogReport.Body("", report) == null);
        }

        private static void Channels(Action<string, bool> check, Func<LocalFeedStore> newStore)
        {
            var files = newStore();
            var catalog = Catalog();
            catalog.Sellable = new HashSet<int> { 10, 11, 20 }; // product 30 is on no channel
            var report = FeedJob.Run(Setting("ch"), new FeedTarget { Source = catalog, Store = files });
            var all = files.Read("feeds/" + report.Build + "/all-products.json");
            check("channel: a product on no sales channel is left out of the files and counted", report.Ok && !all.Contains("\"Thing\"") && all.Contains("Sofa") && report.NotOnAnyChannel == 1 && report.Products == 3);
            check("channel: a category left with no products gets no file", !files.Read("feeds/index.json").Contains("furniture.json"));

            var unknown = newStore();
            var open = Catalog(); open.Sellable = null;
            var openReport = FeedJob.Run(Setting("ch2"), new FeedTarget { Source = open, Store = unknown });
            check("channel: when the store cannot say, nothing is left out and the report warns", openReport.Ok && openReport.Products == 4 && openReport.NotOnAnyChannel == 0 && openReport.Warnings.Any(w => w.Contains("channel")));
        }

        private static void Options(Action<string, bool> check, Func<LocalFeedStore> newStore)
        {
            Func<BigcommerceSetting, string> allProducts = setting =>
            {
                var catalog = Catalog();
                var bed = FeedMapperChecks.Product(10, "Bed A", "BA", 2);
                bed.Options.Add(new CatalogOption { DisplayName = "Size", Labels = { "King", "Queen" } });
                catalog.Products[2] = new List<CatalogProduct> { bed };
                var files = newStore();
                var report = FeedJob.Run(setting, new FeedTarget { Source = catalog, Store = files });
                return files.Read("feeds/" + report.Build + "/bedroom__beds.json");
            };
            var named = Setting("opt1");   // a store with a name, like every installed one
            var text = allProducts(named);
            check("options: a named store gets the Size facet from the product options", text.Contains("\"CustomFieldName\":\"Size\"") && text.Contains("\"Name\":\"King\""));
            var listed = Setting("opt2"); listed.FilterList = "Color";
            check("options: a store with a whitelist gets only the listed fields, no Size", !allProducts(listed).Contains("\"CustomFieldName\":\"Size\""));
        }

        private static void Skipping(Action<string, bool> check, Func<LocalFeedStore> newStore)
        {
            var skipping = newStore(); var other = newStore();
            var a = FeedJob.Run(Setting("skips", skip: "/Furniture/ ; /nothing/"), new FeedTarget { Source = Catalog(), Store = skipping });
            var b = FeedJob.Run(Setting("keeps"), new FeedTarget { Source = Catalog(), Store = other });
            var aFiles = JObject.Parse(skipping.Read("feeds/index.json"))["categories"].Select(c => (string)c["file"]).ToList();
            var bFiles = JObject.Parse(other.Read("feeds/index.json"))["categories"].Select(c => (string)c["file"]).ToList();
            check("skip: the category in SkipCategories has no file for that store", !aFiles.Contains("furniture.json") && aFiles.Count == 3
                && a.Skipped.Any(s => s.Reason == "SkipCategories" && s.Path == "/furniture/"));
            check("skip: another store with the same catalog still gets it", bFiles.Contains("furniture.json") && bFiles.Count == 4);
            check("skip: the skipped category's products are not in that store's search either", !skipping.Read("feeds/" + a.Build + "/all-products.json").Contains("\"Thing\""));
        }

        private static void Failing(Action<string, bool> check, Func<LocalFeedStore> newStore)
        {
            // a first good build, then a run where one category's pages always fail
            var files = newStore();
            var good = Catalog();
            var first = FeedJob.Run(Setting("f"), new FeedTarget { Source = good, Store = files }, () => new DateTime(2026, 11, 12, 1, 0, 0));
            var bad = Catalog(); bad.Broken.Add(3);
            var second = FeedJob.Run(Setting("f"), new FeedTarget { Source = bad, Store = files }, () => new DateTime(2026, 11, 13, 1, 0, 0));
            check("failure: a category whose pages always fail is in the report's errors, the run still finishes",
                second.Error == null && second.Failed.Count == 1 && second.Failed[0].Path == "/sofas/" && second.Failed[0].Error.Contains("category 3") && !second.Ok);
            check("failure: the other categories are built", second.CategoryFiles >= 3 && files.Read("feeds/" + second.Build + "/bedroom__beds.json") != null);
            check("failure: the failed category keeps its previous file, and the report says so",
                second.Failed[0].KeptPrevious && files.Read("feeds/" + second.Build + "/sofas.json") == files.Read("feeds/" + first.Build + "/sofas.json"));

            // a broken subcategory makes its parent incomplete too
            var third = newStore();
            var childBad = Catalog(); childBad.Broken.Add(2);
            var r = FeedJob.Run(Setting("g"), new FeedTarget { Source = childBad, Store = third });
            check("failure: a parent is not built from an incomplete subtree", r.Failed.Select(f => f.Path).OrderBy(p => p).SequenceEqual(new[] { "/bedroom/", "/bedroom/beds/" }) && !r.Ok);

            // nothing could be read at all: nothing is replaced
            var before = files.Read("feeds/index.json");
            var down = Catalog(); down.Unreachable = true;
            var failed = FeedJob.Run(Setting("f"), new FeedTarget { Source = down, Store = files });
            check("failure: an unreachable store ends with the reason and leaves the published files alone", !failed.Ok && failed.Error.Contains("does not answer") && files.Read("feeds/index.json") == before);

            var allBroken = Catalog(); foreach (var c in allBroken.Categories) allBroken.Broken.Add(c.Id);
            var none = FeedJob.Run(Setting("f"), new FeedTarget { Source = allBroken, Store = files });
            check("failure: when no category can be read nothing is published", !none.Ok && none.Error != null && files.Read("feeds/index.json") == before);

            var broken = newStore();
            var upload = FeedJob.Run(Setting("h"), new FeedTarget { Source = Catalog(), Store = new FeedPublisherChecks.FlakyStore(broken) { BreakAfterWrites = 2 } });
            check("failure: an upload that breaks is an error in the report and the index is not there", !upload.Ok && upload.Error.Contains("upload broke") && broken.Read("feeds/index.json") == null);
        }

        private static void Several(Action<string, bool> check, Func<LocalFeedStore> newStore)
        {
            var settings = new[] { Setting("s1"), Setting("s2"), Setting("s3") };
            var stores = settings.ToDictionary(s => s.StoreId, s => newStore());
            var saved = new List<string>();
            var lastSync = new Dictionary<string, DateTime?> { { "s1", null }, { "s2", new DateTime(2026, 11, 1) }, { "s3", null } };
            var opened = new List<string>();
            var reports = FeedRunner.Run(settings,
                s =>
                {
                    opened.Add(s.StoreId);
                    if (s.StoreId == "s2") throw new InvalidOperationException("the store's access token was revoked");
                    return new FeedTarget { Source = Catalog(), Store = stores[s.StoreId] };
                },
                (s, report) =>
                {
                    saved.Add(s.StoreId + ":" + report.Ok);
                    if (report.Ok) lastSync[s.StoreId] = DateTime.Now; // what FeedRun does: LastSync only after a full success
                });
            check("run: three stores, the second fails - the first and the third are built", reports.Count == 3 && reports[0].Ok && reports[2].Ok
                && stores["s1"].Read("feeds/index.json") != null && stores["s3"].Read("feeds/index.json") != null && opened.SequenceEqual(new[] { "s1", "s2", "s3" }));
            check("run: the second has the error and a report saved", !reports[1].Ok && reports[1].Error.Contains("revoked") && saved.SequenceEqual(new[] { "s1:True", "s2:False", "s3:True" }));
            check("run: the second's last successful time is as before, the others have moved", lastSync["s2"] == new DateTime(2026, 11, 1) && lastSync["s1"] != null && lastSync["s3"] != null);

            var failingSave = FeedRunner.Run(new[] { Setting("a"), Setting("b") }, s => new FeedTarget { Source = Catalog(), Store = newStore() },
                (s, report) => { if (s.StoreId == "a") throw new IOException("database is down"); });
            check("run: a result that cannot be saved does not stop the next store", failingSave.Count == 2 && failingSave[1].Ok);

            var skipOnlyOne = FeedRunner.Run(new[] { Setting("35iats0avz"), Setting("other") }, s => new FeedTarget { Source = Catalog(), Store = newStore() }, (s, report) => { });
            check("run: no store is passed over by its name (the old debug filter is gone)", skipOnlyOne.Count == 2 && skipOnlyOne.All(r => r.Ok));
        }

        // ---- over the REST stub: the real source, real BcApi, and not one write to the shop ----
        private static void OverRest(Action<string, bool> check, Func<LocalFeedStore> newStore)
        {
            using (var stub = new RestStub())
            {
                try
                {
                    BcApi.ApiBaseUrl = stub.BaseUrl;
                    stub.Categories = new JArray
                    {
                        RestStub.Category(1, null, "Bedroom", "/bedroom/"),
                        RestStub.Category(2, 1, "Beds", "/bedroom/beds/"),
                        RestStub.Category(3, null, "Sofas", "/sofas/"),
                    };
                    stub.Brands = new JArray();
                    stub.Products[2] = new JArray { RestStub.Product(10, "Bed A", "BA", new[] { 2 }), RestStub.Product(11, "Bed no sku", "", new[] { 2 }) };
                    stub.Products[3] = new JArray { RestStub.Product(20, "Sofa", "S1", new[] { 3 }) };
                    stub.ChannelAssignments = new JArray(new[] { 10, 20 }.Select(id => new JObject { ["product_id"] = id, ["channel_id"] = 1 }));
                    var files = newStore();
                    var source = new RestCatalogSource(new BcApi("", "jobcheck", "token", 0), 3, 0);
                    stub.Requests.Clear();
                    var report = FeedJob.Run(Setting("rest", legacy: true), new FeedTarget { Source = source, Store = files });
                    check("rest job: the files are built from the REST answers, a product on no channel (11) is left out", report.Ok && report.CategoryFiles == 3 && report.Products == 2 && report.NotOnAnyChannel == 1);
                    check("rest job: a product without a SKU is in the files and the report, and the shop got no request but reads",
                        report.ProductsWithoutSkuCount == 0 && stub.Writes.Count == 0 && stub.Requests.Count > 0 && stub.Requests.All(r => r.StartsWith("GET ")));

                    stub.ChannelAssignments = null; // a store without that endpoint: nothing is filtered
                    stub.Fail = r => r.Contains("categories:in=3") ? 500 : 0;
                    var failing = FeedJob.Run(Setting("rest", legacy: false), new FeedTarget { Source = new RestCatalogSource(new BcApi("", "jobcheck", "token", 0), 3, 0), Store = files });
                    check("rest job: a category whose page always fails over the real source ends in the report's errors and the run finishes",
                        !failing.Ok && failing.Error == null && failing.Failed.Count == 1 && failing.Failed[0].Path == "/sofas/" && failing.CategoryFiles == 2 && stub.Writes.Count == 0);
                }
                finally
                {
                    BcApi.ApiBaseUrl = null;
                }
            }
        }
    }
}
