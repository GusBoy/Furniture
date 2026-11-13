using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using BigCommerceAPI;
using FurnitureCommon.Filters;
using FurnitureService.Filter;
using Newtonsoft.Json.Linq;

namespace FurnitureService.Checks
{
    /// <summary>
    /// The real BcApi, StorefrontTokenService and FilterConfigPublisher against the local stub store
    /// (FurnitureFilter/GraphqlAdapter/tools/mock-store). Needs node on the PATH; skipped without it.
    /// </summary>
    internal static class MockStoreChecks
    {
        private const string AppToken = "test-access-token";

        public static void Run(Action<string, bool> check)
        {
            var script = FindServerScript();
            if (script == null) { Console.WriteLine("SKIP mock store checks (tools/mock-store/server.mjs not found)"); return; }

            Process node;
            int port;
            try { node = Start(script, out port); }
            catch (Exception e) { Console.WriteLine("SKIP mock store checks (node is not available: " + e.Message + ")"); return; }

            try
            {
                BcApi.ApiBaseUrl = "http://127.0.0.1:" + port + "/stores/";
                RunChecks(check, "http://127.0.0.1:" + port);
            }
            finally
            {
                BcApi.ApiBaseUrl = null;
                try { if (!node.HasExited) node.Kill(); } catch { }
                node.Dispose();
            }
        }

        private static void RunChecks(Action<string, bool> check, string root)
        {
            var http = new HttpClient();
            Func<string, JObject> state = hash => JObject.Parse(http.GetStringAsync(root + "/__state/" + hash).Result);
            Func<string, string> page = hash => http.GetStringAsync(root + "/bedroom/beds/?store=" + hash).Result;
            Func<string, BcApi> app = hash => new BcApi("", hash, AppToken, 0);
            var url = "https://app.example.com/filters/orange-filters-1.4.0.js";
            var publisher = new FilterConfigPublisher();
            var settings = new FilterSettings
            {
                On = true,
                SortingValue = "featured",
                StorefrontToken = "tok.en",
                TokenExpires = 1900000000L,
                ChannelId = 1,
                FiltersViewModels = new List<CheckBoxViewModel> { new CheckBoxViewModel { Text = "Size", IsChecked = false } },
                RangesViewModels = new List<CheckBoxViewModel> { new CheckBoxViewModel { Text = "Price", IsChecked = true } },
            };

            // ---- the loopback guard ----
            bool refused = false;
            try { BcApi.ApiBaseUrl = "https://api.bigcommerce.com.evil.example/stores/"; } catch (ArgumentException) { refused = true; }
            check("stub: only loopback addresses can replace the API address (a token cannot be sent elsewhere)", refused && BcApi.ApiBaseUrl.StartsWith("http://127.0.0.1:"));

            // ---- store info and errors ----
            var info = app("abc").StoreGet();
            check("stub: GET /v2/store through BcApi returns the store's domains", info.domain == "shop-abc.example.test" && info.secure_url == "https://shop-abc.example.test");
            check("stub: a wrong access token is BcApiException 401", StatusOf(() => new BcApi("", "abc", "bad", 0).StoreGet()) == HttpStatusCode.Unauthorized);
            check("stub: a store without the scope is BcApiException 403", StatusOf(() => app("noscope").StoreGet()) == HttpStatusCode.Forbidden);
            check("stub: an unavailable store is BcApiException 503", StatusOf(() => app("down").FindScript("OrangeFilter")) == HttpStatusCode.ServiceUnavailable);

            // ---- token: issued by the real service, accepted by Storefront GraphQL, with all domains ----
            var logs = new List<string>();
            var tokenService = new StorefrontTokenService(logs.Add, null, TokenLifetime.App);
            var fresh = new FilterSettings();
            check("token: issued for a store with no token", tokenService.EnsureToken(app("abc"), fresh, "abc") == StorefrontTokenOutcome.Issued && !string.IsNullOrEmpty(fresh.StorefrontToken));
            var expiresIn = DateTimeOffset.FromUnixTimeSeconds(fresh.TokenExpires.Value) - DateTimeOffset.UtcNow;
            check("token: valid for about 12 months", expiresIn.TotalDays > 360 && expiresIn.TotalDays < 370);

            var graphql = new HttpRequestMessage(HttpMethod.Post, root + "/graphql") { Content = new StringContent("{\"query\":\"query CategoryTotal($categoryId: Int!) { x }\",\"variables\":{\"categoryId\":2}}", Encoding.UTF8, "application/json") };
            graphql.Headers.Add("Authorization", "Bearer " + fresh.StorefrontToken);
            var graphqlResponse = http.SendAsync(graphql).Result;
            check("token: the issued token works on Storefront GraphQL", graphqlResponse.StatusCode == HttpStatusCode.OK
                && (int)JObject.Parse(graphqlResponse.Content.ReadAsStringAsync().Result)["data"]["site"]["search"]["searchProducts"]["products"]["collectionInfo"]["totalItems"] == 34);

            var origins = state("abc")["issuedTokens"][fresh.StorefrontToken]["origins"].Select(x => (string)x).ToList();
            check("token: allowed domains cover the live domain and the permanent store domain",
                origins.Contains("https://shop-abc.example.test") && origins.Contains("https://store-abc.mybigcommerce.com"));

            var noScopeSettings = new FilterSettings();
            logs.Clear();
            check("token: a store without the scope reports MissingScope and stores nothing",
                tokenService.EnsureToken(app("noscope"), noScopeSettings, "noscope") == StorefrontTokenOutcome.MissingScope && noScopeSettings.StorefrontToken == null && logs.Count == 1);

            // ---- install: both tags created, the page renders them ----
            var created = publisher.Publish(app("abc"), settings, "1.4.0", url, createIfMissing: true);
            check("install: both tags created through the real BcApi", created.Config == TagAction.Created && created.Main == TagAction.Created);
            var tags = state("abc")["scripts"].Cast<JObject>().Where(s => (string)s["owner"] == "app").ToList();
            check("install: tags have the placement the design asks for",
                tags.Count == 2 && tags.Any(t => (string)t["name"] == "OrangeFilterConfig" && (string)t["location"] == "head" && (string)t["kind"] == "script_tag")
                && tags.Any(t => (string)t["name"] == "OrangeFilter" && (string)t["location"] == "footer" && (string)t["src"] == url));
            var html = page("abc");
            check("install: the storefront page carries the config before the script",
                html.Contains("window.OrangeFiltersConfig=") && html.IndexOf("window.OrangeFiltersConfig=", StringComparison.Ordinal) < html.IndexOf("orange-filters-1.4.0.js", StringComparison.Ordinal));
            check("install: the page config has the feeds address and the unticked facet, and no token (the settings still hold one)",
                html.Contains("\"feedsUrl\":\"/content/OrangeFilters/feeds\"") && html.Contains("\"hiddenFacets\":[\"Size\"]") && !html.Contains("tok.en") && !html.Contains("\"token\""));

            // ---- save, token renewal, repeat ----
            var saved = publisher.Publish(app("abc"), settings, "1.4.0", url, createIfMissing: false);
            check("repeat: nothing changed, nothing written", saved.Config == TagAction.Unchanged && saved.Main == TagAction.Unchanged);

            settings.FiltersViewModels[0].IsChecked = true;
            settings.StorefrontToken = "renewed.tok";
            var renewed = publisher.Publish(app("abc"), settings, "1.4.0", url, createIfMissing: false);
            var after = page("abc");
            check("save: partial PUT updates the config and keeps the tag's placement",
                renewed.Config == TagAction.Updated && renewed.Main == TagAction.Unchanged && !after.Contains("renewed.tok") && after.Contains("\"hiddenFacets\":[]")
                && state("abc")["scripts"].Cast<JObject>().Single(s => (string)s["name"] == "OrangeFilterConfig")["location"].ToString() == "head");

            var v2 = publisher.Publish(app("abc"), settings, "1.5.0", FilterConfigPublisher.ScriptUrl("https://app.example.com/filters", "1.5.0"), createIfMissing: false);
            check("version: the script tag moves to the new file", v2.Main == TagAction.Updated && page("abc").Contains("orange-filters-1.5.0.js") && !page("abc").Contains("orange-filters-1.4.0.js"));

            // ---- a store still on the old generator script ----
            var oldStore = publisher.Publish(app("orange5"), settings, "1.4.0", url, createIfMissing: false);
            var oldScripts = state("orange5")["scripts"].Cast<JObject>().ToList();
            check("old script: the app does not see the generator's tag, and a plain save creates nothing",
                oldStore.Config == TagAction.SkippedMissing && oldStore.Main == TagAction.SkippedMissing && oldScripts.Count == 1 && (string)oldScripts[0]["owner"] == "legacy");
            check("old script: the page still loads exactly the old script", page("orange5").Split(new[] { "<script src=" }, StringSplitOptions.None).Length - 1 == 1 && page("orange5").Contains("filterOrangeAppCat5.js"));

            // ---- exact-name lookup against the real list ----
            check("lookup: FindScript finds the config tag by exact name and not by prefix", app("abc").FindScript("OrangeFilterConfig") != null && app("abc").FindScript("OrangeFilterConf") == null);

            // ---- uninstall ----
            var removed = FilterConfigPublisher.RemoveTags(app("abc"));
            check("uninstall: both tags deleted through the real BcApi (204 with an empty body)", removed.Count == 2 && state("abc")["scripts"].Count() == 0);
            check("uninstall: the page has no filter script left", !page("abc").Contains("orange-filters-") && !page("abc").Contains("OrangeFiltersConfig"));
            check("uninstall: removing again is not an error", FilterConfigPublisher.RemoveTags(app("abc")).Count == 0);

            // ---- the generator's tag is not ours to remove ----
            check("uninstall: on an old-script store the app removes nothing and the old tag stays",
                FilterConfigPublisher.RemoveTags(app("orange5")).Count == 0 && page("orange5").Contains("filterOrangeAppCat5.js"));

            // ---- failures reach the caller ----
            bool failed = false;
            try { publisher.Publish(app("down"), settings, "1.4.0", url, createIfMissing: true); } catch (BcApiException e) { failed = e.Status == HttpStatusCode.ServiceUnavailable; }
            check("failure: an unavailable store raises BcApiException 503 out of Publish", failed);
        }

        private static HttpStatusCode? StatusOf(Action call)
        {
            try { call(); return null; }
            catch (BcApiException e) { return e.Status; }
            catch (Exception) { return null; }
        }

        private static string FindServerScript()
        {
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null)
            {
                var candidate = Path.Combine(dir.FullName, "FurnitureFilter", "GraphqlAdapter", "tools", "mock-store", "server.mjs");
                if (File.Exists(candidate)) return candidate;
                dir = dir.Parent;
            }
            return null;
        }

        private static Process Start(string script, out int port)
        {
            var info = new ProcessStartInfo("node", "\"" + script + "\" 0")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
            };
            var process = Process.Start(info);
            var line = Task.Run(() => process.StandardOutput.ReadLine());
            if (!line.Wait(15000) || line.Result == null || !line.Result.StartsWith("LISTENING "))
            {
                try { process.Kill(); } catch { }
                throw new InvalidOperationException("the stub did not report a port");
            }

            port = int.Parse(line.Result.Substring("LISTENING ".Length).Trim());
            return process;
        }
    }
}
