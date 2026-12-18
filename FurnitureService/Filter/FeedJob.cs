using System;
using System.Collections.Generic;
using System.Linq;
using FurnitureCommon;
using FurnitureFeed;

namespace FurnitureService.Filter
{
    /// <summary>What a run of one store needs: its settings and the two ends (catalog to read, folder to write).</summary>
    public class FeedTarget
    {
        public ICatalogSource Source { get; set; }
        public IFeedStore Store { get; set; }
    }

    /// <summary>
    /// One store: read the catalog (REST), turn it into the filter data (FeedMapper), lay the files out (FeedPublisher, and the old client's
    /// files for a store with LegacyFiles), and say what happened (RunReport). Writes to the store's file folder only; nothing is ever
    /// written to the shop. Never throws: a failure becomes the report's error.
    /// </summary>
    public static class FeedJob
    {
        public static RunReport Run(BigcommerceSetting setting, FeedTarget target, Func<DateTime> utcNow = null, Action<string> log = null, string placeholderImage = null)
        {
            utcNow = utcNow ?? (() => DateTime.UtcNow);
            log = log ?? (message => { });
            var started = utcNow();
            var report = new RunReport { StoreId = setting.StoreId, StartedAt = started, LegacyFiles = setting.LegacyFiles };
            try
            {
                Execute(setting, target, started, report, log, placeholderImage);
            }
            catch (Exception ex)
            {
                report.Error = Describe(ex);
                log("failed: " + report.Error);
            }
            var finished = utcNow();
            report.FinishedAt = finished;
            report.Seconds = Math.Round((finished - started).TotalSeconds, 1);
            report.Ok = report.Error == null && report.Failed.Count == 0;
            return report;
        }

        private static void Execute(BigcommerceSetting setting, FeedTarget target, DateTime started, RunReport report, Action<string> log, string placeholder)
        {
            var categories = target.Source.GetCategories();
            var brands = target.Source.GetBrands();
            if (categories.Count == 0) throw new InvalidOperationException("the store returned no visible categories: nothing was published, the files in place stay");

            var mapperSettings = new MapperSettings
            {
                DontLoadProductsFromSubCats = setting.DontLoadProductsFromSubCats,
                DontAddCatsToFilter = setting.DontAddCatsToFilter,
                FilterList = SplitList(setting.FilterList),
                // Product options (Size, ...) become facets for every store; a store with a whitelist (FilterList) gets only the listed custom
                // fields, as before. The old generator did this only for a store without a name, so Size was missing for installed stores.
                IncludeOptions = true,
                PlaceholderImage = placeholder,
            };
            var skip = new HashSet<string>(SplitList(setting.SkipCategories).Select(FeedMapper.NormalizePath), StringComparer.Ordinal);

            // which categories become files
            var buildable = new List<CatalogCategory>();
            foreach (var category in categories.OrderBy(c => FeedMapper.NormalizePath(c.Path), StringComparer.Ordinal).ThenBy(c => c.Id))
            {
                if (string.IsNullOrWhiteSpace(category.Path) || FeedLayout.FileName(category.Path) == null)
                {
                    report.Skipped.Add(new SkippedCategory { Path = category.Path, Name = category.Name, Reason = "no page address" });
                }
                else if (skip.Contains(FeedMapper.NormalizePath(category.Path)))
                {
                    report.Skipped.Add(new SkippedCategory { Path = category.Path, Name = category.Name, Reason = "SkipCategories" });
                }
                else
                {
                    buildable.Add(category);
                }
            }

            // products of every category once: a parent file takes the products of everything below it
            var sellable = target.Source.GetSellableProductIds();
            if (sellable == null) report.Warnings.Add("channel assignments unavailable: products on no sales channel are not left out");
            var leftOut = new HashSet<int>();
            var products = new Dictionary<int, IList<CatalogProduct>>();
            var failedIds = new Dictionary<int, string>();
            foreach (var category in categories)
            {
                try
                {
                    var all = target.Source.GetProducts(category.Id);
                    if (sellable != null)
                    {
                        foreach (var p in all) if (!sellable.Contains(p.Id)) leftOut.Add(p.Id);
                        all = all.Where(p => sellable.Contains(p.Id)).ToList();
                    }
                    products[category.Id] = all;
                }
                catch (CatalogReadException ex)
                {
                    failedIds[category.Id] = ex.Message;
                    log("category not collected: " + category.Path + " - " + ex.Message);
                }
            }

            report.NotOnAnyChannel = leftOut.Count;
            if (failedIds.Count == 0) CountCatalog(categories, products, report);
            var mapper = new FeedMapper(mapperSettings, brands);
            var built = new List<BuiltCategory>();
            var set = new FeedSet { UtcNow = started };
            var now = DateTime.Now;
            foreach (var category in buildable)
            {
                var scope = new List<CatalogCategory> { category };
                if (!mapperSettings.DontLoadProductsFromSubCats) scope.AddRange(FeedMapper.Descendants(category, categories));
                var broken = scope.Where(c => failedIds.ContainsKey(c.Id)).Select(c => failedIds[c.Id]).FirstOrDefault();
                if (broken != null)
                {
                    report.Failed.Add(new FailedCategory { Path = category.Path, Error = broken });
                    set.CarryOver.Add(category.Path);
                    continue;
                }
                var feed = mapper.BuildCategory(category, categories, id => products.ContainsKey(id) ? products[id] : new List<CatalogProduct>(), now);
                built.Add(new BuiltCategory { Category = category, Feed = feed });
            }
            if (built.Count == 0 && buildable.Count > 0) throw new InvalidOperationException("no category could be collected: nothing was published, the files in place stay");

            set.Categories = built;
            set.AllProducts = FeedMapper.BuildAllProducts(built.Select(b => b.Feed));
            var published = FeedPublisher.Publish(target.Store, set);
            report.Build = published.Build;
            report.CategoryFiles = published.CategoryFiles;
            report.Products = set.AllProducts.Count;
            report.AllProductsBytes = published.AllProductsBytes;
            report.Warnings.AddRange(published.Warnings);
            foreach (var kept in published.KeptPrevious)
            {
                var failed = report.Failed.FirstOrDefault(f => f.Path == kept);
                if (failed != null) failed.KeptPrevious = true;
            }

            var withoutSku = mapper.ProductsWithoutSku;
            report.ProductsWithoutSkuCount = withoutSku.Count;
            report.ProductsWithoutSku = withoutSku.Take(RunReport.MaxListed).ToList();

            if (setting.LegacyFiles)
            {
                try
                {
                    LegacyFeedFiles.Write(target.Store, built, set.AllProducts, now, setting.LastSync == null);
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException("the new files are published, but the old client's files failed: " + Describe(ex), ex);
                }
            }
        }

        /// <summary>Every visible category with its own products, and the whole catalog with each product once (for the CRM).</summary>
        private static void CountCatalog(IList<CatalogCategory> categories, Dictionary<int, IList<CatalogProduct>> products, RunReport report)
        {
            var all = new HashSet<int>();
            report.Catalog = new List<CategoryProducts>();
            foreach (var category in categories.OrderBy(c => c.Id))
            {
                IList<CatalogProduct> own;
                if (!products.TryGetValue(category.Id, out own)) own = new List<CatalogProduct>();
                foreach (var p in own) all.Add(p.Id);
                report.Catalog.Add(new CategoryProducts { Id = category.Id, Name = category.Name, Products = own.Select(p => p.Id).Distinct().Count() });
            }
            report.CatalogProducts = all.Count;
        }

        internal static List<string> SplitList(string text)
        {
            return (text ?? "").Split(';').Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
        }

        private static string Describe(Exception ex)
        {
            var text = ex.Message ?? ex.GetType().Name;
            var line = text.Split('\r', '\n')[0];
            return line.Length > 400 ? line.Substring(0, 400) : line;
        }
    }
}
