using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using BigCommerceAPI;
using BigCommerceAPI.Data;

namespace FurnitureService.Checks
{
    /// <summary>
    /// Opt-in checks against a real store. Set FILTER_CHECK_XML to a BigcommerceSettiing*.xml path and
    /// FILTER_CHECK_STORE to a StoreId from it. Secrets are never printed.
    /// </summary>
    internal static class LiveChecks
    {
        public static void Run(Action<string, bool> check)
        {
            var xmlPath = Environment.GetEnvironmentVariable("FILTER_CHECK_XML");
            var storeId = Environment.GetEnvironmentVariable("FILTER_CHECK_STORE");
            if (string.IsNullOrEmpty(xmlPath) || string.IsNullOrEmpty(storeId))
            {
                Console.WriteLine("SKIP live checks (FILTER_CHECK_XML / FILTER_CHECK_STORE not set)");
                return;
            }

            var setting = XDocument.Load(xmlPath).Descendants("BigcommerceSetting")
                .FirstOrDefault(e => (string)e.Element("StoreId") == storeId);
            if (setting == null) { check("live: store found in xml", false); return; }

            var api = new BcApi((string)setting.Element("ClientId"), storeId, (string)setting.Element("AccessToken"), 0);

            var store = api.StoreGet();
            check("live: GET /v2/store returns domains", store != null && !string.IsNullOrEmpty(store.domain) && !string.IsNullOrEmpty(store.secure_url));
            Console.WriteLine("     domain=" + store.domain + " secure_url=" + store.secure_url);

            var expires = DateTimeOffset.UtcNow.AddDays(1).ToUnixTimeSeconds();
            var token = api.StorefrontTokenCreate(new StorefrontTokenRequest
            {
                expires_at = expires,
                allowed_cors_origins = { store.secure_url }
            });
            check("live: POST /v3/storefront/api-token returns a token", !string.IsNullOrEmpty(token));
            Console.WriteLine("     token length=" + (token == null ? 0 : token.Length));

            // Real published settings.json of the store: publish the token into a copy, upload is captured, not sent.
            var settingsUrl = store.secure_url.TrimEnd('/') + "/content/OrangeFilters/Category/settings.json";
            string published;
            using (var web = new System.Net.WebClient()) { web.Headers["User-Agent"] = "Mozilla/5.0"; published = web.DownloadString(settingsUrl); }
            var tmp = Path.Combine(Path.GetTempPath(), "live-settings-" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                File.WriteAllText(tmp, published);
                string captured = null;
                var svc = new FurnitureService.Filter.StorefrontTokenService(m => Console.WriteLine("     log: " + m));
                var outcome = svc.PublishToken(api, storeId, tmp, "dav://captured", "u", "p", (u, src, l, p) => captured = File.ReadAllText(src));
                var before = Newtonsoft.Json.JsonConvert.DeserializeObject<FurnitureCommon.Filters.FilterSettings>(published);
                var after = captured == null ? null : Newtonsoft.Json.JsonConvert.DeserializeObject<FurnitureCommon.Filters.FilterSettings>(captured);
                check("live: token published into a copy of the real settings.json", outcome == FurnitureService.Filter.StorefrontTokenOutcome.Issued && after != null && !string.IsNullOrEmpty(after.StorefrontToken));
                check("live: real merchant settings unchanged (On, sorting, facets, ranges)",
                    after != null && after.On == before.On && after.SortingValue == before.SortingValue
                    && after.FiltersViewModels.Count == before.FiltersViewModels.Count
                    && after.FiltersViewModels.Select(f => f.Text + f.IsChecked).SequenceEqual(before.FiltersViewModels.Select(f => f.Text + f.IsChecked))
                    && after.RangesViewModels.Select(f => f.Text + f.IsChecked).SequenceEqual(before.RangesViewModels.Select(f => f.Text + f.IsChecked)));
            }
            finally { try { File.Delete(tmp); } catch { } }

            // Script Manager write round-trip. It changes the store (a temporary tag is created and removed),
            // so it runs only with an explicit FILTER_CHECK_SCRIPTS=1.
            if (Environment.GetEnvironmentVariable("FILTER_CHECK_SCRIPTS") == "1")
            {
                RunScriptRoundTrip(api, check);
            }
            else
            {
                Console.WriteLine("SKIP live Script Manager write check (FILTER_CHECK_SCRIPTS=1 not set)");
            }

            // A rejected token must surface the HTTP status through BcApiException.
            try
            {
                new BcApi("x", storeId, "bad-token", 0).StoreGet();
                check("live: bad token raises BcApiException with status 401", false);
            }
            catch (BcApiException e)
            {
                check("live: bad token raises BcApiException with status 401", (int)e.Status == 401);
            }
            catch (Exception)
            {
                check("live: bad token raises BcApiException with status 401", false);
            }
        }

        private static void RunScriptRoundTrip(BcApi api, Action<string, bool> check)
        {
            var name = "OrangeFilterCheckTmp-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            string uuid = null;
            try
            {
                var created = api.AddScript(new BigCommerceAPI.Data.Script.Script
                {
                    name = name,
                    description = "temporary check, safe to delete",
                    kind = "script_tag",
                    html = "<script>/* check v1 */</script>",
                    location = "footer",
                    visibility = "all_pages",
                    load_method = "default",
                    consent_category = "essential",
                    auto_uninstall = true,
                });
                uuid = created == null || created.data == null ? null : created.data.uuid;
                check("live: script created with a uuid", !string.IsNullOrEmpty(uuid));

                var found = api.FindScript(name);
                check("live: FindScript finds it by exact name", found != null && found.uuid == uuid);
                check("live: FindScript does not match by prefix", api.FindScript(name.Substring(0, name.Length - 3)) == null);

                api.UpdateScript(uuid, new BigCommerceAPI.Data.Script.Script { name = name, html = "<script>/* check v2 */</script>" });
                var updated = api.FindScript(name);
                check("live: UpdateScript changed html", updated != null && updated.html != null && updated.html.Contains("check v2"));
            }
            finally
            {
                if (!string.IsNullOrEmpty(uuid))
                {
                    try { api.DeleteScriptByUuid(uuid); } catch (Exception e) { Console.WriteLine("     cleanup failed, delete tag " + name + " by hand: " + e.Message); }
                }
            }

            check("live: temporary script is gone", api.FindScript(name) == null);
        }
    }
}
