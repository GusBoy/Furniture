using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace FurnitureFeed
{
    public class BuiltCategory
    {
        public CatalogCategory Category { get; set; }
        public CategoryFeed Feed { get; set; }
    }

    /// <summary>Everything one run produced for one store, ready to be laid out as files.</summary>
    public class FeedSet
    {
        /// <summary>UTC time of the run; names the build folder and is the files' <c>generatedAt</c>.</summary>
        public DateTime UtcNow { get; set; }
        public List<BuiltCategory> Categories { get; set; } = new List<BuiltCategory>();
        public List<FeedProduct> AllProducts { get; set; } = new List<FeedProduct>();
        /// <summary>Addresses of categories that could not be collected: the previous build's file is carried over when there is one.</summary>
        public List<string> CarryOver { get; set; } = new List<string>();
    }

    public class PublishResult
    {
        public string Build { get; set; }
        public int CategoryFiles { get; set; }
        public long AllProductsBytes { get; set; }
        /// <summary>Size of the suggestions' light file (gzip) as stored.</summary>
        public long SuggestBytes { get; set; }
        public List<string> KeptPrevious { get; set; } = new List<string>();
        public List<string> Warnings { get; set; } = new List<string>();
    }

    /// <summary>
    /// Lays a <see cref="FeedSet"/> out under "feeds/": a new folder per build, the table of contents (index.json) written last.
    /// Until that last write the client keeps reading the previous build, so a run that breaks halfway changes nothing it can see.
    /// Folders older than the previous build are removed at the end.
    /// </summary>
    public static class FeedPublisher
    {
        public static PublishResult Publish(IFeedStore store, FeedSet set)
        {
            var generatedAt = new DateTimeOffset(DateTime.SpecifyKind(set.UtcNow, DateTimeKind.Utc)).ToUnixTimeMilliseconds();
            var result = new PublishResult();

            var previous = ReadIndex(store);
            var previousBuild = previous == null ? null : (string)previous["build"];

            var build = set.UtcNow.ToString("yyyyMMddHHmmss");
            for (var n = 1; build == previousBuild; n++) build = set.UtcNow.ToString("yyyyMMddHHmmss") + "-" + n;
            result.Build = build;

            var entries = new List<JObject>();
            foreach (var built in set.Categories.OrderBy(c => FeedMapper.NormalizePath(c.Category.Path), StringComparer.Ordinal))
            {
                var file = FeedLayout.FileName(built.Category.Path);
                if (file == null || built.Feed.ProductsView.Count == 0) continue;
                var category = new JObject
                {
                    ["id"] = built.Category.Id, ["name"] = built.Category.Name, ["path"] = built.Feed.CategoryUrl, ["productCount"] = built.Feed.ProductsView.Count,
                };
                var content = new JObject
                {
                    ["format"] = FeedLayout.Format, ["generatedAt"] = generatedAt, ["signature"] = FeedLayout.Signature,
                    ["category"] = category, ["feed"] = JObject.FromObject(built.Feed),
                };
                store.Write(FeedLayout.BuildPath(build, file), content.ToString(Formatting.None));
                entries.Add(new JObject { ["path"] = built.Feed.CategoryUrl, ["name"] = built.Category.Name, ["file"] = file, ["products"] = built.Feed.ProductsView.Count });
                result.CategoryFiles++;
            }

            // a category that could not be collected keeps what the client had for it, so one bad category does not take its page away
            if (previousBuild != null && previous["categories"] is JArray previousEntries)
            {
                foreach (var path in set.CarryOver)
                {
                    var file = FeedLayout.FileName(path);
                    var old = previousEntries.OfType<JObject>().FirstOrDefault(e => (string)e["file"] == file);
                    if (file == null || old == null || entries.Any(e => (string)e["file"] == file)) continue;
                    var text = store.Read(FeedLayout.BuildPath(previousBuild, file));
                    if (text == null) continue;
                    store.Write(FeedLayout.BuildPath(build, file), text);
                    var kept = new JObject { ["path"] = old["path"], ["file"] = file, ["products"] = old["products"], ["stale"] = true };
                    if (old["name"] != null) kept["name"] = old["name"]; // an index from before the names has none to carry
                    entries.Add(kept);
                    result.KeptPrevious.Add(path);
                }
            }

            var all = new JObject
            {
                ["format"] = FeedLayout.Format, ["generatedAt"] = generatedAt, ["signature"] = FeedLayout.Signature,
                ["products"] = JArray.FromObject(set.AllProducts),
            };
            var allText = all.ToString(Formatting.None);
            store.Write(FeedLayout.BuildPath(build, FeedLayout.AllProductsFile), allText);
            result.AllProductsBytes = System.Text.Encoding.UTF8.GetByteCount(allText);

            // the suggestions' light file: the same products in the same order, the suggestions' fields only (SuggestFile)
            var suggest = SuggestFile.Compress(SuggestFile.Build(set.AllProducts, generatedAt));
            store.WriteBytes(FeedLayout.BuildPath(build, FeedLayout.SuggestFile), suggest, SuggestFile.ContentType);
            result.SuggestBytes = suggest.Length;

            var index = new JObject
            {
                ["format"] = FeedLayout.Format, ["generatedAt"] = generatedAt, ["build"] = build, ["signature"] = FeedLayout.Signature,
                ["categories"] = new JArray(entries.OrderBy(e => (string)e["path"], StringComparer.Ordinal)),
            };
            store.Write(FeedLayout.IndexPath, index.ToString(Formatting.None)); // last: from here on the client sees the new build

            try
            {
                foreach (var folder in store.ListFolders(FeedLayout.Folder))
                {
                    if (folder == build || folder == previousBuild) continue;
                    store.DeleteFolder(FeedLayout.Folder + "/" + folder);
                }
            }
            catch (Exception ex)
            {
                result.Warnings.Add("old builds were not removed: " + ex.Message);
            }
            return result;
        }

        private static JObject ReadIndex(IFeedStore store)
        {
            var text = store.Read(FeedLayout.IndexPath);
            if (string.IsNullOrWhiteSpace(text)) return null;
            try { return JObject.Parse(text); } catch (JsonException) { return null; }
        }
    }
}
