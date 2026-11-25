using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FurnitureFeed;
using FurnitureService.Filter;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace FurnitureService.Checks
{
    /// <summary>FeedPublisher on a local folder and on the WebDAV stub, the legacy files, and the WebDAV store itself.</summary>
    internal static class FeedPublisherChecks
    {
        /// <summary>Passes everything to a store, remembers the writes in order, and can break after a number of them.</summary>
        internal sealed class FlakyStore : IFeedStore
        {
            private readonly IFeedStore inner;
            public readonly List<string> Writes = new List<string>();
            public int BreakAfterWrites = int.MaxValue;
            /// <summary>Paths whose upload breaks.</summary>
            public Func<string, bool> BreakOn = path => false;

            public FlakyStore(IFeedStore inner) { this.inner = inner; }

            public void Write(string path, string content)
            {
                if (Writes.Count >= BreakAfterWrites || BreakOn(path)) throw new IOException("the upload broke");
                inner.Write(path, content);
                Writes.Add(path);
            }
            public void WriteBytes(string path, byte[] content, string contentType)
            {
                if (Writes.Count >= BreakAfterWrites || BreakOn(path)) throw new IOException("the upload broke");
                inner.WriteBytes(path, content, contentType);
                Writes.Add(path);
            }
            public string Read(string path) { return inner.Read(path); }
            public IList<string> ListFolders(string path) { return inner.ListFolders(path); }
            public void DeleteFolder(string path) { inner.DeleteFolder(path); }
        }

        private static string TempFolder()
        {
            return Path.Combine(Path.GetTempPath(), "feed-checks-" + Guid.NewGuid().ToString("N"));
        }

        internal static FeedSet Sample(DateTime utc, int beds = 3)
        {
            var mapper = new FeedMapper(new MapperSettings(), null);
            var bedroom = FeedMapperChecks.Cat(1, null, "Bedroom", "/bedroom");
            var bedsCat = FeedMapperChecks.Cat(2, 1, "Beds", "/bedroom/beds");
            var all = new List<CatalogCategory> { bedroom, bedsCat };
            var products = Enumerable.Range(1, beds).Select(i => FeedMapperChecks.Product(i, "Bed " + i, "SKU-" + i, 2)).ToList();
            Func<int, IList<CatalogProduct>> of = id => id == 2 ? products : new List<CatalogProduct>();
            var set = new FeedSet { UtcNow = utc };
            foreach (var c in all) set.Categories.Add(new BuiltCategory { Category = c, Feed = mapper.BuildCategory(c, all, of, utc) });
            set.AllProducts = FeedMapper.BuildAllProducts(set.Categories.Select(c => c.Feed));
            return set;
        }

        public static void Run(Action<string, bool> check)
        {
            Names(check);
            Layout(check);
            Bytes(check);
            Legacy(check);
            Dav(check);
        }

        private static void Names(Action<string, bool> check)
        {
            check("names: file name of a category address follows the client's rule",
                FeedLayout.FileName("/Bedroom/Bedroom-Sets/") == "bedroom__bedroom-sets.json" && FeedLayout.FileName("/living-room") == "living-room.json"
                && FeedLayout.FileName("/Bedroom/Beds?x=1#top") == "bedroom__beds.json" && FeedLayout.FileName("/") == null && FeedLayout.FileName("") == null);
            check("names: special characters are percent-encoded like encodeURIComponent",
                FeedLayout.FileName("/Sofas & Chairs/(new)!") == "sofas%20%26%20chairs__(new)!.json" && FeedLayout.FileName("/café") == "caf%C3%A9.json");
            var shared = RepoPaths.Find("FurnitureFilter", "GraphqlAdapter", "test", "fixtures", "feed-file-names.json");
            if (shared == null) Console.WriteLine("SKIP names: shared file-name list not found");
            else
            {
                var cases = (JArray)JObject.Parse(File.ReadAllText(shared))["cases"];
                var wrong = cases.Where(c => FeedLayout.FileName((string)c["address"]) != (c["file"].Type == JTokenType.Null ? null : (string)c["file"])).Select(c => (string)c["address"]).ToList();
                check("names: the server names " + cases.Count + " addresses as the client's list does (shared with the client's tests)" + (wrong.Count > 0 ? " - differs: " + string.Join(", ", wrong) : ""), wrong.Count == 0);
            }
            check("names: the old client's file name keeps the address as the store has it",
                FeedLayout.LegacyCategoryFileName("/Living-Room") == "_living-room.json" && FeedLayout.LegacyCategoryFileName("/Bedroom/Beds/") == "_bedroom_beds_.json");
        }

        private static void Layout(Action<string, bool> check)
        {
            var folder = TempFolder();
            try
            {
                var local = new LocalFeedStore(folder);
                var store = new FlakyStore(local);
                var first = FeedPublisher.Publish(store, Sample(new DateTime(2026, 11, 12, 1, 0, 0)));
                check("layout: a build folder with the category files and all-products, and the index", first.Build == "20261112010000" && first.CategoryFiles == 2
                    && local.Read("feeds/20261112010000/bedroom.json") != null && local.Read("feeds/20261112010000/bedroom__beds.json") != null
                    && local.Read("feeds/20261112010000/all-products.json") != null && local.Read("feeds/index.json") != null);
                check("layout: the index is written last", store.Writes.Last() == "feeds/index.json" && store.Writes.Count(w => w == "feeds/index.json") == 1);

                var index = JObject.Parse(local.Read("feeds/index.json"));
                check("layout: index names the build and lists every file",
                    (string)index["build"] == first.Build && (int)index["format"] == 1 && (string)index["signature"] == FeedLayout.Signature
                    && index["categories"].Count() == 2 && (string)index["categories"][1]["file"] == "bedroom__beds.json" && (int)index["categories"][1]["products"] == 3);
                check("layout: every index entry names its category",
                    (string)index["categories"][0]["name"] == "Bedroom" && (string)index["categories"][1]["name"] == "Beds");
                var file = JObject.Parse(local.Read("feeds/20261112010000/bedroom__beds.json"));
                check("layout: a category file is {format, generatedAt, signature, category, feed}",
                    (int)file["format"] == 1 && (long)file["generatedAt"] > 0 && (string)file["signature"] == FeedLayout.Signature
                    && (string)file["category"]["path"] == "/bedroom/beds" && (int)file["category"]["id"] == 2 && file["feed"]["ProductsView"].Count() == 3);
                var all = JObject.Parse(local.Read("feeds/20261112010000/all-products.json"));
                check("layout: all-products is {format, generatedAt, signature, products}", all["products"].Count() == 3 && (string)all["signature"] == FeedLayout.Signature);

                var suggestBytes = local.ReadBytes("feeds/20261112010000/suggest.json.gz");
                var suggest = suggestBytes == null ? null : JObject.Parse(SuggestFile.Decompress(suggestBytes));
                check("layout: the build has the suggestions' light file (gzip), the same products in the same order as all-products",
                    suggest != null && suggestBytes[0] == 0x1f && suggestBytes[1] == 0x8b && first.SuggestBytes == suggestBytes.Length
                    && suggest["products"].Select(r => (int)r[0]).SequenceEqual(all["products"].Select(p => (int)p["ID"]))
                    && (int)suggest["format"] == 1 && (string)suggest["signature"] == FeedLayout.Signature && (long)suggest["generatedAt"] == (long)all["generatedAt"]);
                check("layout: the light file is written before the index",
                    store.Writes.IndexOf("feeds/20261112010000/suggest.json.gz") >= 0 && store.Writes.IndexOf("feeds/20261112010000/suggest.json.gz") < store.Writes.IndexOf("feeds/index.json"));
                check("layout: the index keeps its format and signature and lists no new file", (int)index["format"] == FeedLayout.Format && (string)index["signature"] == "rest-1"
                    && index["categories"].All(c => (string)c["file"] != FeedLayout.SuggestFile));

                // the light file's upload fails
                var beforeSuggest = local.Read("feeds/index.json");
                var suggestBreaks = new FlakyStore(local) { BreakOn = path => path.EndsWith("/" + FeedLayout.SuggestFile) };
                Exception suggestBroke = null;
                try { FeedPublisher.Publish(suggestBreaks, Sample(new DateTime(2026, 11, 12, 2, 0, 0))); } catch (Exception e) { suggestBroke = e; }
                check("layout: a failed upload of the light file throws and leaves the old index",
                    suggestBroke != null && local.Read("feeds/index.json") == beforeSuggest && !suggestBreaks.Writes.Contains("feeds/index.json"));

                // a run that breaks halfway
                var before = local.Read("feeds/index.json");
                var breaking = new FlakyStore(local) { BreakAfterWrites = 1 };
                Exception broke = null;
                try { FeedPublisher.Publish(breaking, Sample(new DateTime(2026, 11, 13, 1, 0, 0), beds: 5)); } catch (Exception e) { broke = e; }
                check("layout: a broken upload throws", broke != null);
                check("layout: after it the index is the old one and the old build is whole",
                    local.Read("feeds/index.json") == before && local.Read("feeds/20261112010000/bedroom__beds.json") != null && local.Read("feeds/20261112010000/all-products.json") != null);

                // the next run succeeds and cleans up
                var second = FeedPublisher.Publish(local, Sample(new DateTime(2026, 11, 14, 1, 0, 0)));
                var folders = local.ListFolders("feeds").OrderBy(f => f).ToList();
                check("layout: the broken half-build is removed, the previous build stays next to the new one",
                    folders.SequenceEqual(new[] { "20261112010000", "20261114010000" }));
                var third = FeedPublisher.Publish(local, Sample(new DateTime(2026, 11, 15, 1, 0, 0)));
                check("layout: builds older than the previous one are removed", local.ListFolders("feeds").OrderBy(f => f).SequenceEqual(new[] { "20261114010000", "20261115010000" }));

                var again = FeedPublisher.Publish(local, Sample(new DateTime(2026, 11, 15, 1, 0, 0)));
                check("layout: two builds in the same second do not share a folder", again.Build != third.Build && local.Read("feeds/" + third.Build + "/bedroom.json") != null);

                // a category that could not be collected keeps the previous file
                var carrySet = Sample(new DateTime(2026, 11, 16, 1, 0, 0));
                carrySet.Categories.RemoveAll(c => c.Category.Id == 2);
                carrySet.CarryOver.Add("/bedroom/beds");
                var carried = FeedPublisher.Publish(local, carrySet);
                var carriedIndex = JObject.Parse(local.Read("feeds/index.json"));
                check("layout: a category that was not collected keeps its previous file, marked stale",
                    carried.KeptPrevious.SequenceEqual(new[] { "/bedroom/beds" }) && local.Read("feeds/" + carried.Build + "/bedroom__beds.json") != null
                    && carriedIndex["categories"].Any(c => (string)c["file"] == "bedroom__beds.json" && (bool?)c["stale"] == true));

                check("layout: a carried entry keeps the name from the old index",
                    carriedIndex["categories"].Any(c => (string)c["file"] == "bedroom__beds.json" && (string)c["name"] == "Beds")
                    && (int)carriedIndex["format"] == 1 && (string)carriedIndex["signature"] == FeedLayout.Signature);

                // an old index without names carries nothing to copy
                var nameless = JObject.Parse(local.Read("feeds/index.json"));
                foreach (var c in nameless["categories"]) ((JObject)c).Remove("name");
                local.Write("feeds/index.json", nameless.ToString(Formatting.None));
                var carryAgain = Sample(new DateTime(2026, 11, 16, 2, 0, 0));
                carryAgain.Categories.RemoveAll(c => c.Category.Id == 2);
                carryAgain.CarryOver.Add("/bedroom/beds");
                FeedPublisher.Publish(local, carryAgain);
                check("layout: a carried entry from an index without names has none",
                    JObject.Parse(local.Read("feeds/index.json"))["categories"].Any(c => (string)c["file"] == "bedroom__beds.json" && c["name"] == null));

                var emptyCategory = Sample(new DateTime(2026, 11, 17, 1, 0, 0), beds: 0);
                FeedPublisher.Publish(local, emptyCategory);
                check("layout: a category without products gets no file",
                    JObject.Parse(local.Read("feeds/index.json"))["categories"].Count() == 0);
            }
            finally
            {
                try { Directory.Delete(folder, true); } catch { }
            }
        }

        // ---- files from bytes (the gzip suggestion file) ----
        private static readonly byte[] GzipLike = { 0x1f, 0x8b, 0x08, 0x00, 0xef, 0xbb, 0xbf, 0xff, 0xfe, 0x00, 0x0d, 0x0a, 0x80, 0xc3, 0x28 };

        private static void Bytes(Action<string, bool> check)
        {
            var folder = TempFolder();
            try
            {
                var local = new LocalFeedStore(folder);
                local.WriteBytes("feeds/b/suggest.json.gz", GzipLike, "application/octet-stream");
                var back = local.ReadBytes("feeds/b/suggest.json.gz");
                check("bytes: a local file from bytes reads back the same bytes (starts 1f 8b, no BOM added, invalid UTF-8 kept)",
                    back != null && back.SequenceEqual(GzipLike) && back[0] == 0x1f && back[1] == 0x8b);
                local.Write("feeds/b/text.json", "{\"a\":\"é\"}");
                var text = local.ReadBytes("feeds/b/text.json");
                check("bytes: a text file is still UTF-8 without a BOM", text[0] == (byte)'{' && local.Read("feeds/b/text.json") == "{\"a\":\"é\"}");
                var flaky = new FlakyStore(local) { BreakAfterWrites = 0 };
                check("bytes: a failed byte write throws", !Try(() => flaky.WriteBytes("feeds/b/other.gz", GzipLike, "application/octet-stream")) && local.ReadBytes("feeds/b/other.gz") == null);
            }
            finally
            {
                try { Directory.Delete(folder, true); } catch { }
            }

            using (var dav = new DavStub())
            {
                var store = new WebDavFeedStore(dav.BaseUrl, DavStub.User, DavStub.Password, retries: 1, pauseMs: 0);
                store.WriteBytes("feeds/b/suggest.json.gz", GzipLike, "application/octet-stream");
                check("bytes: over WebDAV the body arrives unchanged, typed application/octet-stream",
                    dav.Bytes("feeds/b/suggest.json.gz") != null && dav.Bytes("feeds/b/suggest.json.gz").SequenceEqual(GzipLike) && dav.ContentType("feeds/b/suggest.json.gz") == "application/octet-stream");
                store.Write("feeds/b/text.json", "{}");
                check("bytes: a text file over WebDAV is still typed JSON", dav.ContentType("feeds/b/text.json") == "application/json; charset=utf-8");
                dav.Fail = r => r.StartsWith("PUT feeds/b/broken.gz") ? 500 : 0;
                check("bytes: a failed byte upload over WebDAV throws", !Try(() => store.WriteBytes("feeds/b/broken.gz", GzipLike, "application/octet-stream")) && dav.Bytes("feeds/b/broken.gz") == null);
                dav.Fail = r => 0;
            }
        }

        // ---- the old client's files ----
        private static void Legacy(Action<string, bool> check)
        {
            var saved = OrangeRestChecks.Load();
            var folder = TempFolder();
            try
            {
                var local = new LocalFeedStore(folder);
                var utc = new DateTime(2026, 11, 12, 1, 0, 0);
                var set = Sample(utc);
                var written = LegacyFeedFiles.Write(local, set.Categories, set.AllProducts, new DateTime(2026, 11, 12, 10, 0, 0), firstBuild: true);
                check("legacy: category files by the old names, all-products, stats and (first build) settings",
                    written == 5 && local.Read("Category/_bedroom.json") != null && local.Read("Category/_bedroom_beds.json") != null
                    && local.Read("AllProducts/ProductsViewAll.json") != null && local.Read("AllProducts/stats.json") != null && local.Read("Category/settings.json") != null);

                var category = JObject.Parse(local.Read("Category/_bedroom_beds.json"));
                check("legacy: a category file has the old object's members",
                    string.Join(",", category.Properties().Select(p => p.Name)) == "Updated,CategoryName,CategoryUrl,CustomFilds,Products,ProductsView,Filters");
                var sample = JArray.Parse(File.ReadAllText(RepoPaths.Find("FurnitureFilter", "GraphqlAdapter", "test", "fixtures", "orange5-products.feed.json")));
                var sampleKeys = ((JObject)sample[0]).Properties().Select(p => p.Name).OrderBy(n => n, StringComparer.Ordinal).ToList();
                var ourKeys = ((JObject)category["ProductsView"][0]).Properties().Select(p => p.Name).OrderBy(n => n, StringComparer.Ordinal).ToList();
                check("legacy: a product has the members of the file now on orange5 (" + sampleKeys.Count + ")", sampleKeys.SequenceEqual(ourKeys));
                var facet = (JObject)category["CustomFilds"][0];
                check("legacy: a facet has the old members", facet["CustomFieldName"] != null && facet["CastomFields"][0]["ProductIds"] != null && facet["CastomFields"][0]["ProductInventoryListAll"] != null && facet["CastomFields"][0]["Count"] != null);
                check("legacy: all-products is a flat array of products", JArray.Parse(local.Read("AllProducts/ProductsViewAll.json")).Count == 3);
                var stats = JObject.Parse(local.Read("AllProducts/stats.json"));
                check("legacy: stats.json is {Updated: time}", stats.Properties().Count() == 1 && stats["Updated"] != null && stats["Updated"].Type == JTokenType.Date);

                var settings = JObject.Parse(local.Read("Category/settings.json"));
                check("legacy: settings.json has the members of the one published on orange5, every facet ticked",
                    string.Join(",", settings.Properties().Select(p => p.Name).Where(n => new[] { "FiltersViewModels", "SortingValue", "StoreId", "On", "RangesViewModels", "RatingList" }.Contains(n)))
                    == "FiltersViewModels,SortingValue,StoreId,On,RangesViewModels,RatingList"
                    && settings["FiltersViewModels"].All(f => (bool)f["IsChecked"]) && settings["FiltersViewModels"].Select(f => (string)f["Text"]).SequenceEqual(new[] { "Category", "Brand" }));

                var other = TempFolder();
                try
                {
                    var second = new LocalFeedStore(other);
                    LegacyFeedFiles.Write(second, set.Categories, set.AllProducts, DateTime.Now, firstBuild: false);
                    check("legacy: settings.json is written on the first build only (a later build leaves the merchant's file alone)", second.Read("Category/settings.json") == null);
                }
                finally { try { Directory.Delete(other, true); } catch { } }

                if (saved != null)
                {
                    var living = saved.Build("/living-room", new MapperSettings());
                    var parity = new LocalFeedStore(TempFolder());
                    var built = new List<BuiltCategory> { new BuiltCategory { Category = saved.ByPath("/living-room"), Feed = living } };
                    LegacyFeedFiles.Write(parity, built, living.ProductsView, DateTime.Now, false);
                    check("legacy: orange5's /living-room is written as Category/_living-room.json, the name the file has now", parity.Read("Category/_living-room.json") != null);
                    try { Directory.Delete(((LocalFeedStore)parity).Root, true); } catch { }
                }
            }
            finally
            {
                try { Directory.Delete(folder, true); } catch { }
            }
        }

        // ---- WebDavFeedStore against the Digest stub ----
        private static void Dav(Action<string, bool> check)
        {
            using (var dav = new DavStub())
            {
                var store = new WebDavFeedStore(dav.BaseUrl, DavStub.User, DavStub.Password, retries: 3, pauseMs: 0);

                store.Write("feeds/20261112010000/bedroom.json", "{\"a\":1}");
                check("webdav: a file in nested folders is written (folders created, Digest accepted)", dav.File("feeds/20261112010000/bedroom.json") == "{\"a\":1}" && dav.Folders.Contains("/dav/content/OrangeFilters/feeds"));
                check("webdav: an existing folder (405) is not an error", Try(() => store.Write("feeds/20261112010000/second.json", "{}")) && dav.File("feeds/20261112010000/second.json") == "{}");
                check("webdav: read returns the text, a missing file is null", store.Read("feeds/20261112010000/bedroom.json") == "{\"a\":1}" && store.Read("feeds/nothing.json") == null);

                dav.Put("feeds/20261110010000/x.json", "{}");
                dav.Put("Category/_bedroom.json", "{}");
                check("webdav: list folders returns the subfolders only", store.ListFolders("feeds").OrderBy(f => f).SequenceEqual(new[] { "20261110010000", "20261112010000" }));
                check("webdav: list of a folder that is not there is empty", store.ListFolders("nothing").Count == 0);
                store.DeleteFolder("feeds/20261110010000");
                check("webdav: a folder is deleted with its files, deleting a missing one is not an error",
                    dav.File("feeds/20261110010000/x.json") == null && dav.File("feeds/20261112010000/bedroom.json") != null && Try(() => store.DeleteFolder("feeds/20261110010000")));

                var failures = 0;
                dav.Fail = r => r.StartsWith("PUT feeds/retry.json") && ++failures <= 2 ? 503 : 0;
                store.Write("feeds/retry.json", "{\"r\":1}");
                check("webdav: a server error is repeated and the file lands", dav.File("feeds/retry.json") == "{\"r\":1}" && failures == 3);

                dav.Fail = r => r.StartsWith("PUT feeds/forbidden.json") ? 403 : 0;
                dav.Requests.Clear();
                var refused = Try(() => store.Write("feeds/forbidden.json", "{}"));
                check("webdav: a refusal (403) throws and is not repeated", !refused && dav.Requests.Count(r => r.StartsWith("PUT feeds/forbidden.json")) == 1);

                dav.Fail = r => r.StartsWith("PUT feeds/always.json") ? 500 : 0;
                dav.Requests.Clear();
                var gaveUp = Try(() => store.Write("feeds/always.json", "{}"));
                check("webdav: a server that always fails ends after the repeats (1 + 3 tries) with an error", !gaveUp && dav.Requests.Count(r => r.StartsWith("PUT feeds/always.json")) == 4);
                dav.Fail = r => 0;

                var wrong = new WebDavFeedStore(dav.BaseUrl, DavStub.User, "wrong", retries: 3, pauseMs: 0);
                dav.Requests.Clear();
                check("webdav: a wrong password throws and is not repeated", !Try(() => wrong.Write("feeds/x.json", "{}")) && dav.File("feeds/x.json") == null);

                // the whole publisher over WebDAV
                var set = Sample(new DateTime(2026, 11, 20, 1, 0, 0));
                var result = FeedPublisher.Publish(store, set);
                check("webdav: the publisher lays a build out over WebDAV and the index points at it",
                    dav.File("feeds/index.json") != null && (string)JObject.Parse(dav.File("feeds/index.json"))["build"] == result.Build && dav.File("feeds/" + result.Build + "/all-products.json") != null);
                var davSuggest = dav.Bytes("feeds/" + result.Build + "/suggest.json.gz");
                check("webdav: the light file lands byte for byte as application/octet-stream",
                    davSuggest != null && davSuggest.Length == result.SuggestBytes && davSuggest[0] == 0x1f && davSuggest[1] == 0x8b
                    && dav.ContentType("feeds/" + result.Build + "/suggest.json.gz") == "application/octet-stream"
                    && JObject.Parse(SuggestFile.Decompress(davSuggest))["products"].Count() == set.AllProducts.Count);
                check("webdav: and removed the old builds (kept: the previous build and this one)",
                    store.ListFolders("feeds").SequenceEqual(new[] { result.Build }));
            }
        }

        private static bool Try(Action action)
        {
            try { action(); return true; } catch (Exception) { return false; }
        }
    }
}
