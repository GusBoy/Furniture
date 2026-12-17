using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FilterAppWeb.Helper;
using Newtonsoft.Json.Linq;

namespace FurnitureService.Checks
{
    /// <summary>
    /// The app side of the admin events (openspec/changes/filter-analytics, admin-setup.feature): what AdminEvents builds and how
    /// AdminTracker sends it. "Приём недоступен" of the feature is checked here: the admin must not notice the ingest at all.
    /// The ingest side of the same bodies runs in OrangeFilters.Analytics.Specs, which links AdminEvents.cs.
    /// </summary>
    internal static class AdminTrackerChecks
    {
        private const string Key = "checks-admin-key-0123456789";
        private const string Endpoint = "https://ingest.example.com/e";

        private sealed class Stub : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _answer;
            public readonly List<HttpRequestMessage> Requests = new List<HttpRequestMessage>();
            public readonly List<string> Bodies = new List<string>();

            public Stub(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> answer) { _answer = answer; }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
            {
                lock (Requests) Requests.Add(request);
                var body = request.Content == null ? null : await request.Content.ReadAsStringAsync();
                lock (Bodies) Bodies.Add(body);
                return await _answer(request, ct);
            }

            public static Stub Answering(HttpStatusCode code) =>
                new Stub((r, ct) => Task.FromResult(new HttpResponseMessage(code)));
        }

        public static void Run(Action<string, bool> check)
        {
            Urls(check);
            Bodies(check);
            Sending(check);
            IngestDown(check);
        }

        private static void Urls(Action<string, bool> check)
        {
            check("admin: /e of the ingest becomes /a", AdminTracker.AdminUrl("https://ingest.example.com/e")?.ToString() == "https://ingest.example.com/a");
            check("admin: a path before /e is kept", AdminTracker.AdminUrl("https://example.com/analytics/e")?.ToString() == "https://example.com/analytics/a");
            check("admin: http is not an address", AdminTracker.AdminUrl("http://ingest.example.com/e") == null);
            check("admin: another path is not an address", AdminTracker.AdminUrl("https://ingest.example.com/events") == null);
            check("admin: an address with a query is not an address", AdminTracker.AdminUrl("https://ingest.example.com/e?x=1") == null);
            check("admin: empty config sends nothing", !new AdminTracker("", Key).Enabled && !new AdminTracker(null, Key).Enabled);
            check("admin: a short server key sends nothing", !new AdminTracker(Endpoint, "short").Enabled && !new AdminTracker(Endpoint, null).Enabled);
            check("admin: an address and a key enable it", new AdminTracker(Endpoint, Key).Enabled);
        }

        private static void Bodies(Action<string, bool> check)
        {
            var shop = AdminEvents.Shop(" https://orange5.com ", "Full", "k-orange5", 0.5);
            check("admin: shop carries domain, mode, key and sample",
                (string)shop["domain"] == "https://orange5.com" && (string)shop["mode"] == "full" && (string)shop["key"] == "k-orange5" && (double)shop["sample"] == 0.5);
            check("admin: no domain, no shop", AdminEvents.Shop("", "full", "k", null) == null);
            check("admin: no mode reads as off", (string)AdminEvents.Shop("https://a.com", null, null, null)["mode"] == "off");

            var installed = AdminEvents.Installed(" ABC123 ", "17", shop);
            check("admin: store hash goes trimmed and in lower case", (string)installed["store"] == "abc123" && (string)installed["name"] == "app_installed");
            check("admin: the user goes as the BigCommerce user ID", (string)installed["user"] == "17");

            var uninstalled = AdminEvents.Uninstalled("abc123");
            check("admin: uninstall carries no user and no shop", uninstalled["user"] == null && uninstalled["shop"] == null);

            var opened = AdminEvents.Opened("abc123", "17", false, shop);
            check("admin: opening sends app_opened and settings_viewed",
                opened.Count == 2 && (string)opened[0]["name"] == "app_opened" && (string)opened[1]["name"] == "settings_viewed");
            check("admin: Открытие с неготовыми настройками (ready = false)", (bool)opened[1]["props"]["ready"] == false);

            var before = "{\"On\":true,\"AnalyticsMode\":\"counts\",\"StorefrontToken\":\"eyJ\",\"TokenExpires\":1,\"Inner\":{\"OwnerEmail\":\"a@b.c\"}}";
            var after = "{\"On\":false,\"AnalyticsMode\":\"full\",\"StorefrontToken\":\"eyJ2\",\"TokenExpires\":2}";
            var saved = AdminEvents.Saved("abc123", "17", before, after, shop);
            var text = string.Join("", saved.Select(e => e.ToString()));
            check("admin: settings_saved carries both snapshots", (string)saved[0]["name"] == "settings_saved" && saved[0]["before"] != null && saved[0]["after"] != null);
            check("admin: snapshots leave without token and e-mail fields",
                !text.Contains("StorefrontToken") && !text.Contains("TokenExpires") && !text.Contains("eyJ") && !text.Contains("@"));
            check("admin: a changed mode adds analytics_mode_changed",
                saved.Count == 2 && (string)saved[1]["name"] == "analytics_mode_changed" && (string)saved[1]["props"]["from"] == "counts" && (string)saved[1]["props"]["to"] == "full");
            check("admin: the same mode adds nothing", AdminEvents.Saved("abc123", "17", after, after, shop).Count == 1);
            check("admin: a first save has no before", AdminEvents.Saved("abc123", "17", null, after, shop)[0]["before"].Type == JTokenType.Null);
            check("admin: a broken settings file is no snapshot", AdminEvents.Snapshot("{oops") == null);

            check("admin: Синонимы сверх лимита (reason synonyms)",
                (string)AdminEvents.SaveFailed("abc123", "17", "synonyms", shop)["props"]["reason"] == "synonyms");
            check("admin: token reason is cut to 60 characters",
                ((string)AdminEvents.TokenProblem("abc123", new string('x', 100), shop)["props"]["reason"]).Length == 60);
            check("admin: Ушёл, не сохранив (settings_left_unsaved)",
                (string)AdminEvents.LeftUnsaved("abc123", "17", shop)["name"] == "settings_left_unsaved");
        }

        private static void Sending(Action<string, bool> check)
        {
            var stub = Stub.Answering(HttpStatusCode.NoContent);
            var tracker = new AdminTracker(Endpoint, Key, stub);
            var ok = tracker.SendAsync(AdminEvents.Uninstalled("abc123")).GetAwaiter().GetResult();
            var request = stub.Requests.Single();
            check("admin: an event goes to /a and 204 is success", ok && request.Method == HttpMethod.Post && request.RequestUri.ToString() == "https://ingest.example.com/a");
            check("admin: the server key goes as Bearer", request.Headers.Authorization.Scheme == "Bearer" && request.Headers.Authorization.Parameter == Key);
            check("admin: the body is the event as JSON",
                request.Content.Headers.ContentType.MediaType == "application/json" && JObject.Parse(stub.Bodies.Single())["name"].ToString() == "app_uninstalled");

            var logs = new List<string>();
            var refused = new AdminTracker(Endpoint, Key, Stub.Answering(HttpStatusCode.Unauthorized), log: logs.Add);
            check("admin: a refusal is false and logged, not thrown",
                !refused.SendAsync(AdminEvents.Uninstalled("abc123")).GetAwaiter().GetResult() && logs.Count == 1 && logs[0].Contains("401"));

            var off = Stub.Answering(HttpStatusCode.NoContent);
            new AdminTracker("", Key, off).Send(AdminEvents.Uninstalled("abc123")).GetAwaiter().GetResult();
            check("admin: not configured: no request at all", off.Requests.Count == 0);

            var ordered = Stub.Answering(HttpStatusCode.NoContent);
            new AdminTracker(Endpoint, Key, ordered).Send(AdminEvents.Opened("abc123", "17", true, null)).GetAwaiter().GetResult();
            check("admin: several events go in order",
                ordered.Bodies.Count == 2 && JObject.Parse(ordered.Bodies[0])["name"].ToString() == "app_opened" && JObject.Parse(ordered.Bodies[1])["name"].ToString() == "settings_viewed");
        }

        // admin-setup.feature, "Приём недоступен": the settings are saved and the page answers, whatever the ingest does
        private static void IngestDown(Action<string, bool> check)
        {
            var logs = new List<string>();
            var throwing = new AdminTracker(Endpoint, Key, new Stub((r, ct) => { throw new HttpRequestException("connection refused"); }), log: logs.Add);
            bool sent = true;
            Exception thrown = null;
            try { sent = throwing.SendAsync(AdminEvents.Uninstalled("abc123")).GetAwaiter().GetResult(); } catch (Exception ex) { thrown = ex; }
            check("admin: Приём недоступен: an ingest that is down throws nothing", thrown == null && !sent && logs.Any(l => l.Contains("connection refused")));

            var hanging = new AdminTracker(Endpoint, Key, new Stub(async (r, ct) => { await Task.Delay(TimeSpan.FromSeconds(30), ct); return new HttpResponseMessage(HttpStatusCode.NoContent); }),
                timeout: TimeSpan.FromMilliseconds(200), log: logs.Add);
            var clock = Stopwatch.StartNew();
            var answered = hanging.SendAsync(AdminEvents.Uninstalled("abc123")).GetAwaiter().GetResult();
            check("admin: Приём недоступен: a hanging ingest gives up at the timeout", !answered && clock.Elapsed < TimeSpan.FromSeconds(3));

            clock.Restart();
            var background = new AdminTracker(Endpoint, Key, new Stub(async (r, ct) => { await Task.Delay(TimeSpan.FromSeconds(30), ct); return new HttpResponseMessage(HttpStatusCode.NoContent); }),
                timeout: TimeSpan.FromSeconds(1)).Send(AdminEvents.Opened("abc123", "17", true, null));
            check("admin: Приём недоступен: the page does not wait for the send", clock.Elapsed < TimeSpan.FromMilliseconds(500));
            Exception late = null;
            try { background.GetAwaiter().GetResult(); } catch (Exception ex) { late = ex; }
            check("admin: Приём недоступен: the background send ends without an error", late == null);

            check("admin: the default timeout is short", AdminTracker.DefaultTimeout <= TimeSpan.FromSeconds(2));
        }
    }
}
