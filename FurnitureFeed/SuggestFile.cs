using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace FurnitureFeed
{
    /// <summary>
    /// The light file of a build for the suggestions under the search box (<see cref="FeedLayout.SuggestFile"/>): the products of
    /// all-products in the same order, only what the suggestions search and draw, one array per product, gzip-compressed.
    /// <code>{ "format": 1, "generatedAt": ..., "signature": "rest-1", "fields": [...], "products": [[...], ...] }</code>
    /// The client (Scripts/storefront/src/search/lightproducts.js) turns the arrays back into products by the names in "fields".
    /// </summary>
    public static class SuggestFile
    {
        /// <summary>Order of the values in each product's array.</summary>
        public static readonly string[] Fields = { "id", "name", "sku", "brand", "category", "categoryUrl", "categories", "facets", "image", "salePrice", "price", "url" };

        /// <summary>
        /// Custom fields that are not facet values in the search (besides Category, which goes to "categories"): the client's rule in
        /// search/index.js (fieldOf "facets": not Category, not Brand, not NON_FACET_FIELDS of config.js). The two must stay the same;
        /// the sample file in GraphqlAdapter/test/fixtures is checked on both sides.
        /// </summary>
        public static readonly ISet<string> NotFacets = new HashSet<string> { "Brand", "Dimensions", "Dimesnions", "Weight" };

        public const string CategoryField = "Category";

        /// <summary>The content type the file is stored with: the host must not re-encode or compress the body again.</summary>
        public const string ContentType = "application/octet-stream";

        public static JObject Build(IEnumerable<FeedProduct> products, long generatedAt)
        {
            var rows = new JArray();
            foreach (var p in products)
            {
                var fields = p.CustomField ?? new List<FeedField>();
                rows.Add(new JArray(
                    p.ID, p.Name, p.Sku, p.BrandName, p.Category, p.CategoryUrl,
                    new JArray(fields.Where(f => f != null && f.Name == CategoryField).Select(f => f.Value)),
                    new JArray(fields.Where(f => f != null && f.Name != CategoryField && !NotFacets.Contains(f.Name)).Select(f => f.Value)),
                    p.Image, p.SalePriceStr, p.PriceStr, p.DetailsUrl));
            }
            return new JObject
            {
                ["format"] = FeedLayout.Format, ["generatedAt"] = generatedAt, ["signature"] = FeedLayout.Signature,
                ["fields"] = new JArray(Fields), ["products"] = rows,
            };
        }

        /// <summary>The file's bytes: the JSON (UTF-8, no BOM) compressed with gzip.</summary>
        public static byte[] Compress(JObject file)
        {
            var json = new UTF8Encoding(false).GetBytes(file.ToString(Formatting.None));
            using (var output = new MemoryStream())
            {
                using (var gzip = new GZipStream(output, CompressionLevel.Optimal, leaveOpen: true)) gzip.Write(json, 0, json.Length);
                return output.ToArray();
            }
        }

        /// <summary>The JSON text of a compressed file (checks, tools).</summary>
        public static string Decompress(byte[] content)
        {
            using (var input = new GZipStream(new MemoryStream(content), CompressionMode.Decompress))
            using (var reader = new StreamReader(input, new UTF8Encoding(false))) return reader.ReadToEnd();
        }
    }
}
