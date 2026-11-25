using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FurnitureFeed;
using Newtonsoft.Json.Linq;

namespace FurnitureService.Checks
{
    /// <summary>
    /// The light file of the suggestions (SuggestFile): its shape, the facet rule shared with the client, its size, and the sample file both
    /// sides check against (GraphqlAdapter/test/fixtures/orange5-suggest.sample.json).
    /// </summary>
    internal static class SuggestFileChecks
    {
        /// <summary>generatedAt of the sample file: fixed, so the file does not change from run to run.</summary>
        internal const long SampleGeneratedAt = 1764028800000;
        internal const int SizeBudget = 200 * 1024;

        public static void Run(Action<string, bool> check)
        {
            Shape(check);
            Rule(check);
            Size(check);
            Sample(check);
        }

        internal static List<FeedProduct> Orange5Products()
        {
            var path = RepoPaths.Find("FurnitureFilter", "GraphqlAdapter", "test", "fixtures", "orange5-products.feed.json");
            return path == null ? null : JArray.Parse(File.ReadAllText(path)).ToObject<List<FeedProduct>>();
        }

        private static void Shape(Action<string, bool> check)
        {
            var products = Orange5Products();
            if (products == null) { Console.WriteLine("SKIP suggest: orange5-products.feed.json not found"); return; }
            var bytes = SuggestFile.Compress(SuggestFile.Build(products, SampleGeneratedAt));
            check("suggest: the file is gzip (starts 1f 8b)", bytes.Length > 2 && bytes[0] == 0x1f && bytes[1] == 0x8b);
            var file = JObject.Parse(SuggestFile.Decompress(bytes));
            check("suggest: unpacked it has format, generatedAt, signature and fields in the designed order",
                (int)file["format"] == FeedLayout.Format && (long)file["generatedAt"] == SampleGeneratedAt && (string)file["signature"] == FeedLayout.Signature
                && file["fields"].Select(f => (string)f).SequenceEqual(new[] { "id", "name", "sku", "brand", "category", "categoryUrl", "categories", "facets", "image", "salePrice", "price", "url" }));
            var rows = (JArray)file["products"];
            check("suggest: as many products as all-products (" + products.Count + "), same order, same ids",
                rows.Count == products.Count && rows.Select(r => (int)r[0]).SequenceEqual(products.Select(p => p.ID)));
            check("suggest: every product is one array as long as fields", rows.All(r => r is JArray && r.Count() == SuggestFile.Fields.Length));
            var first = products[0];
            var row = (JArray)rows[0];
            check("suggest: name, sku, brand, category, address, image, prices and link are the product's",
                (string)row[1] == first.Name && (string)row[2] == first.Sku && (string)row[3] == first.BrandName && (string)row[4] == first.Category
                && (string)row[5] == first.CategoryUrl && (string)row[8] == first.Image && (string)row[9] == first.SalePriceStr && (string)row[10] == first.PriceStr
                && (string)row[11] == first.DetailsUrl);
            var allMatch = products.Select((p, i) => new { p, r = (JArray)rows[i] }).All(x =>
                x.r[6].Select(v => (string)v).SequenceEqual(x.p.CustomField.Where(f => f.Name == "Category").Select(f => f.Value))
                && x.r[7].Select(v => (string)v).SequenceEqual(x.p.CustomField.Where(f => !new[] { "Category", "Brand", "Dimensions", "Dimesnions", "Weight" }.Contains(f.Name)).Select(f => f.Value)));
            check("suggest: categories and facets of every orange5 product follow the client's rule", allMatch);
        }

        private static void Rule(Action<string, bool> check)
        {
            var product = new FeedProduct
            {
                ID = 7, Name = "Sofa", CustomField = new List<FeedField>
                {
                    new FeedField { Name = "Category", Value = "Living Room" }, new FeedField { Name = "Brand", Value = "Ashley" },
                    new FeedField { Name = "Color", Value = "Gray" }, new FeedField { Name = "Dimensions", Value = "80 x 30" },
                    new FeedField { Name = "Dimesnions", Value = "81 x 31" }, new FeedField { Name = "Weight", Value = "50" },
                    new FeedField { Name = "Category", Value = "Sofas" }, new FeedField { Name = "Material", Value = null },
                },
            };
            var row = (JArray)SuggestFile.Build(new[] { product, new FeedProduct { ID = 8, CustomField = null } }, 0)["products"][0];
            check("suggest: categories are the Category values in order", row[6].Select(v => (string)v).SequenceEqual(new[] { "Living Room", "Sofas" }));
            check("suggest: facets leave out Category, Brand, Dimensions, Dimesnions and Weight, keep the rest (an empty value too)",
                row[7].Select(v => (string)v).SequenceEqual(new[] { "Gray", null }));
            var none = (JArray)SuggestFile.Build(new[] { new FeedProduct { ID = 8, CustomField = null } }, 0)["products"][0];
            check("suggest: a product without custom fields has empty categories and facets, missing texts are null",
                none[6].Count() == 0 && none[7].Count() == 0 && none[1].Type == JTokenType.Null && none[8].Type == JTokenType.Null);
        }

        /// <summary>
        /// The sample both sides check: the unpacked light file of orange5-products.feed.json. FILTER_WRITE_SUGGEST_SAMPLE=yes writes it
        /// (after a deliberate change of the file or of the facet rule); otherwise any difference is a failure. The client's test
        /// (storefront-light.test.js) builds its search from it and from the full products and compares the answers.
        /// </summary>
        private static void Sample(Action<string, bool> check)
        {
            var products = Orange5Products();
            var fixtures = RepoPaths.Find("FurnitureFilter", "GraphqlAdapter", "test", "fixtures");
            if (products == null || fixtures == null) { Console.WriteLine("SKIP suggest: sample (fixtures not found)"); return; }
            var path = Path.Combine(fixtures, "orange5-suggest.sample.json");
            var built = SuggestFile.Build(products, SampleGeneratedAt);
            if (Environment.GetEnvironmentVariable("FILTER_WRITE_SUGGEST_SAMPLE") == "yes")
            {
                File.WriteAllText(path, SampleText(built), new System.Text.UTF8Encoding(false));
                Console.WriteLine("WROTE " + path);
            }
            var saved = File.Exists(path) ? JObject.Parse(File.ReadAllText(path)) : null;
            check("suggest: the file built from orange5-products.feed.json is the sample orange5-suggest.sample.json (FILTER_WRITE_SUGGEST_SAMPLE=yes rewrites it)",
                saved != null && JToken.DeepEquals(saved, built));
            var changed = (JObject)built.DeepClone();
            ((JArray)changed["products"][0][7]).Add("Gray");
            check("suggest: one more facet value in one product is a difference from the sample", saved != null && !JToken.DeepEquals(saved, changed));
        }

        /// <summary>The sample as text: the head on one line, then one product per line, so a change shows as a readable diff.</summary>
        private static string SampleText(JObject file)
        {
            var head = (JObject)file.DeepClone();
            head.Remove("products");
            var headText = head.ToString(Newtonsoft.Json.Formatting.None);
            var rows = ((JArray)file["products"]).Select(r => r.ToString(Newtonsoft.Json.Formatting.None));
            return headText.Substring(0, headText.Length - 1) + ",\"products\":[\n" + string.Join(",\n", rows) + "\n]}\n";
        }

        // the real catalog of orange5 is not in the repo (2.28 MB): FILTER_CHECK_ALL_PRODUCTS names a saved feeds/<build>/all-products.json
        private static void Size(Action<string, bool> check)
        {
            var path = Environment.GetEnvironmentVariable("FILTER_CHECK_ALL_PRODUCTS");
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) { Console.WriteLine("SKIP suggest: size on the whole catalog (FILTER_CHECK_ALL_PRODUCTS not set)"); return; }
            var all = JObject.Parse(File.ReadAllText(path));
            var products = ((JArray)all["products"]).ToObject<List<FeedProduct>>();
            var file = SuggestFile.Build(products, SampleGeneratedAt);
            var bytes = SuggestFile.Compress(file);
            var unpacked = System.Text.Encoding.UTF8.GetByteCount(file.ToString(Newtonsoft.Json.Formatting.None));
            check("suggest: on " + products.Count + " products (" + new FileInfo(path).Length + " bytes of all-products) the file is " + bytes.Length
                + " bytes (" + unpacked + " unpacked), budget " + SizeBudget, bytes.Length <= SizeBudget);
        }
    }
}
