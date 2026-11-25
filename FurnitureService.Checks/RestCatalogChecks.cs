using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BigCommerceAPI;
using FurnitureFeed;
using FurnitureService.Filter;
using Newtonsoft.Json.Linq;

namespace FurnitureService.Checks
{
    /// <summary>RestCatalogSource over the real BcApi against the local REST stub (RestStub).</summary>
    internal static class RestCatalogChecks
    {
        private const string Hash = "restcheck";

        private static T Within<T>(Func<T> work, out bool finished)
        {
            var task = Task.Run(work);
            finished = task.Wait(30000);
            return finished ? task.Result : default(T);
        }

        public static void Run(Action<string, bool> check)
        {
            using (var stub = new RestStub())
            {
                try
                {
                    BcApi.ApiBaseUrl = stub.BaseUrl;
                    Scenarios(stub, check);
                }
                finally
                {
                    BcApi.ApiBaseUrl = null;
                }
            }
        }

        private static RestCatalogSource Source(List<string> log = null, int retries = 3)
        {
            return new RestCatalogSource(new BcApi("", Hash, "token", 0), retries, 0, log == null ? (Action<string>)null : log.Add);
        }

        private static void Scenarios(RestStub stub, Action<string, bool> check)
        {
            // ---- categories and brands ----
            stub.Categories = new JArray
            {
                RestStub.Category(1, null, "Bedroom", "/bedroom/"),
                RestStub.Category(2, 1, "Beds", "/bedroom/beds/", sortOrder: 4),
                RestStub.Category(3, null, "Hidden", "/hidden/", visible: false),
                RestStub.Category(4, null, "No page", null),
            };
            stub.Brands = new JArray { new JObject { ["id"] = 7, ["name"] = "Acme" } };
            var source = Source();
            var categories = source.GetCategories();
            check("rest: only visible categories come back", categories.Select(c => c.Id).SequenceEqual(new[] { 1, 2, 4 }));
            check("rest: a category carries its parent and its address", categories[1].ParentId == 1 && categories[1].Path == "/bedroom/beds/" && categories[1].Name == "Beds");
            check("rest: a category without a page address has no path", categories[2].Path == null);
            check("rest: a category carries its place in the store's menu (sort_order)", categories[1].SortOrder == 4 && categories[0].SortOrder == 0);
            var brands = source.GetBrands();
            check("rest: brands", brands.Count == 1 && brands[0].Id == 7 && brands[0].Name == "Acme");

            // ---- products: paging, visibility, conversion ----
            var many = new JArray();
            for (var i = 1; i <= 120; i++) many.Add(RestStub.Product(i, "Bed " + i, "SKU-" + i, new[] { 2 }, visible: i % 10 != 0));
            many.Add(many[0].DeepClone()); // a repeated row (the platform can repeat across pages when the catalog moves)
            var first = (JObject)many[0];
            first["options"] = new JArray { new JObject { ["display_name"] = "Size", ["option_values"] = new JArray { new JObject { ["label"] = "King" }, new JObject { ["label"] = "Queen" } } } };
            first["custom_fields"] = new JArray { new JObject { ["name"] = "Color", ["value"] = "Red" } };
            first["price"] = 879.99; first["width"] = 30.5; first["brand_id"] = 7; first["is_featured"] = true; first["sort_order"] = 3;
            stub.Products[2] = many;
            stub.Requests.Clear();
            var products = source.GetProducts(2);
            check("rest: every page is read until the last one (121 rows in 3 pages of 50)", stub.RequestsMatching("categories:in=2") == 3);
            check("rest: only visible products, each once", products.Count == 108 && products.Select(p => p.Id).Distinct().Count() == 108);
            var p1 = products.First(p => p.Id == 1);
            check("rest: product fields", p1.Name == "Bed 1" && p1.Sku == "SKU-1" && p1.Price == 879.99f && p1.Width == 30.5f && p1.BrandId == 7 && p1.IsFeatured && p1.SortOrder == 3
                && p1.DetailsUrl == "/bed-1/" && p1.CategoryIds.SequenceEqual(new[] { 2 }));
            check("rest: the thumbnail is the picture", p1.ImageUrl == "https://cdn.example.test/p/1/thumb.jpg");
            check("rest: options and custom fields come through",
                p1.Options.Count == 1 && p1.Options[0].DisplayName == "Size" && p1.Options[0].Labels.SequenceEqual(new[] { "King", "Queen" })
                && p1.CustomFields.Count == 1 && p1.CustomFields[0].Name == "Color" && p1.CustomFields[0].Value == "Red");
            check("rest: the request asks for visible products of that category and no variants",
                stub.Requests.Any(r => r.Contains("is_visible=true") && r.Contains("include=options,custom_fields,images") && !r.Contains("variants")));

            var noThumb = new JArray { RestStub.Product(501, "No thumb", "N", new[] { 4 }, thumbnail: false) };
            stub.Products[4] = noThumb;
            check("rest: without a thumbnail the first image by order is the picture", source.GetProducts(4)[0].ImageUrl == "https://cdn.example.test/p/501/second.jpg");

            // ---- failures: bounded, never a loop ----
            stub.Products[5] = new JArray { RestStub.Product(601, "Doomed", "D", new[] { 5 }) };
            stub.Fail = r => r.Contains("categories:in=5") ? 500 : 0;
            stub.Requests.Clear();
            var log = new List<string>();
            bool finished;
            CatalogReadException failure = null;
            Within(() =>
            {
                try { Source(log).GetProducts(5); } catch (CatalogReadException e) { failure = e; }
                return 0;
            }, out finished);
            check("rest: a page that always fails ends the category (it does not loop)", finished && failure != null);
            check("rest: and does so after 1 try + 3 repeats", stub.RequestsMatching("categories:in=5") == 4 && log.Count == 3);
            check("rest: the failure names the category and the page", failure != null && failure.Message.Contains("category 5") && failure.Message.Contains("page 1"));

            var calls = 0;
            stub.Fail = r => r.Contains("categories:in=2") && ++calls <= 2 ? 503 : 0;
            check("rest: a page that fails twice and then answers is read", Source().GetProducts(2).Count == 108 && calls >= 3);

            stub.Fail = r => r.Contains("categories:in=2") ? 403 : 0;
            stub.Requests.Clear();
            CatalogReadException refused = null;
            try { Source().GetProducts(2); } catch (CatalogReadException e) { refused = e; }
            check("rest: a refusal (403) is not repeated", refused != null && stub.RequestsMatching("categories:in=2") == 1);

            var limited = 0;
            stub.Fail = r => r.Contains("categories:in=2") && ++limited <= 2 ? 429 : 0;
            stub.Requests.Clear();
            check("rest: 429 is waited out and the page is read", Source().GetProducts(2).Count == 108 && stub.RequestsMatching("categories:in=2") == 5);

            stub.Fail = r => r.Contains("categories:in=2") ? 429 : 0;
            stub.Requests.Clear();
            CatalogReadException never = null;
            Within(() =>
            {
                try { Source().GetProducts(2); } catch (CatalogReadException e) { never = e; }
                return 0;
            }, out finished);
            check("rest: a store that answers 429 for ever does not hold the run for ever", finished && never != null);

            stub.Fail = r => 0;
            check("rest: nothing in all of this wrote to the store", stub.Writes.Count == 0);
        }
    }
}
