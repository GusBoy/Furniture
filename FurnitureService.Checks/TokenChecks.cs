using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using BigCommerceAPI;
using BigCommerceAPI.Data;
using FurnitureCommon.Filters;
using FurnitureService.Filter;
using Newtonsoft.Json;

namespace FurnitureService.Checks
{
    internal static class TokenChecks
    {
        private static readonly DateTimeOffset Now = new DateTimeOffset(2026, 11, 10, 12, 0, 0, TimeSpan.Zero);
        private static long At(TimeSpan fromNow) { return Now.Add(fromNow).ToUnixTimeSeconds(); }

        private class FakeApi : IStorefrontTokenApi
        {
            public int StoreCalls, TokenCalls;
            public StorefrontTokenRequest LastRequest;
            public Exception Fail;
            public StoreInfo Store = new StoreInfo { id = "abc123", domain = "shop.example.com", secure_url = "https://Shop.Example.com/" };

            public StoreInfo StoreGet() { StoreCalls++; return Store; }

            public string StorefrontTokenCreate(StorefrontTokenRequest request)
            {
                TokenCalls++;
                LastRequest = request;
                if (Fail != null) throw Fail;
                return "new-token-" + TokenCalls;
            }
        }

        public static void Run(Action<string, bool> check)
        {
            // ---- rotation boundaries (spec: rotate when less than 2 days remain) ----
            check("rotation: no token", StorefrontTokenPolicy.NeedsRotation(null, At(TimeSpan.FromDays(10)), Now));
            check("rotation: no expiry", StorefrontTokenPolicy.NeedsRotation("t", null, Now));
            check("rotation: expired", StorefrontTokenPolicy.NeedsRotation("t", At(TimeSpan.FromHours(-1)), Now));
            check("rotation: 1 day left", StorefrontTokenPolicy.NeedsRotation("t", At(TimeSpan.FromDays(1)), Now));
            check("rotation: 2 days minus 1 second", StorefrontTokenPolicy.NeedsRotation("t", At(TimeSpan.FromDays(2).Subtract(TimeSpan.FromSeconds(1))), Now));
            check("no rotation: exactly 2 days", !StorefrontTokenPolicy.NeedsRotation("t", At(TimeSpan.FromDays(2)), Now));
            check("no rotation: 3 days left", !StorefrontTokenPolicy.NeedsRotation("t", At(TimeSpan.FromDays(3)), Now));
            check("expiry is 14 days ahead", StorefrontTokenPolicy.NewExpiry(Now) == At(TimeSpan.FromDays(14)));

            // ---- app lifetime: 12 months, renew when less than 30 days remain ----
            var app = TokenLifetime.App;
            check("app rotation: no token", app.NeedsRotation(null, At(TimeSpan.FromDays(100)), Now));
            check("app rotation: no expiry", app.NeedsRotation("t", null, Now));
            check("app rotation: 29 days left", app.NeedsRotation("t", At(TimeSpan.FromDays(29)), Now));
            check("app rotation: 30 days minus 1 second", app.NeedsRotation("t", At(TimeSpan.FromDays(30).Subtract(TimeSpan.FromSeconds(1))), Now));
            check("app no rotation: exactly 30 days", !app.NeedsRotation("t", At(TimeSpan.FromDays(30)), Now));
            check("app no rotation: 31 days left", !app.NeedsRotation("t", At(TimeSpan.FromDays(31)), Now));
            check("app expiry is 12 months ahead", app.NewExpiry(Now) == Now.AddMonths(12).ToUnixTimeSeconds());
            check("app expiry is one calendar year (2027-11-10)", app.NewExpiry(Now) == new DateTimeOffset(2027, 11, 10, 12, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds());
            check("daily preset unchanged: 14 days, rotate under 2", TokenLifetime.Daily.NewExpiry(Now) == At(TimeSpan.FromDays(14))
                && TokenLifetime.Daily.RotateBeforeDays == 2);
            bool rejected = false;
            try { new TokenLifetime(0, 0, 1); } catch (ArgumentOutOfRangeException) { rejected = true; }
            check("lifetime: zero validity rejected", rejected);

            // ---- CORS origins ----
            var origins = StorefrontTokenPolicy.AllowedOrigins(
                new StoreInfo { domain = "shop.example.com", secure_url = "https://Shop.Example.com/" }, "ABC123");
            check("origins: live, secure_url (deduplicated) and permanent domain",
                origins.Count == 2 && origins.Contains("https://shop.example.com") && origins.Contains("https://store-abc123.mybigcommerce.com"));
            var originsHttp = StorefrontTokenPolicy.AllowedOrigins(new StoreInfo { domain = "x.com", secure_url = "http://x.com" }, "h");
            check("origins: non-https secure_url dropped, domain kept as https", originsHttp.SequenceEqual(new[] { "https://x.com", "https://store-h.mybigcommerce.com" }));

            // ---- EnsureToken ----
            var logs = new List<string>();
            var service = new StorefrontTokenService(logs.Add, () => Now);

            var api = new FakeApi();
            var fresh = new FilterSettings { StorefrontToken = "keep", TokenExpires = At(TimeSpan.FromDays(10)), ChannelId = 1 };
            check("ensure: valid token is left alone", service.EnsureToken(api, fresh, "abc123") == StorefrontTokenOutcome.Unchanged
                && api.StoreCalls == 0 && api.TokenCalls == 0 && fresh.StorefrontToken == "keep");

            var old = new FilterSettings { StorefrontToken = "old", TokenExpires = At(TimeSpan.FromDays(1)), On = true, SortingValue = "featured" };
            check("ensure: expiring token is replaced", service.EnsureToken(api, old, "abc123") == StorefrontTokenOutcome.Issued
                && old.StorefrontToken == "new-token-1" && old.TokenExpires == StorefrontTokenPolicy.NewExpiry(Now) && old.ChannelId == 1);
            check("ensure: request carries expiry and all origins",
                api.LastRequest.expires_at == StorefrontTokenPolicy.NewExpiry(Now) && api.LastRequest.channel_id == 1
                && api.LastRequest.allowed_cors_origins.Count == 2);
            check("ensure: merchant fields untouched", old.On && old.SortingValue == "featured");

            var forbidden = new FakeApi { Fail = new BcApiException(HttpStatusCode.Forbidden, "HttpStatus:403") };
            var noScope = new FilterSettings { On = true };
            logs.Clear();
            check("ensure: 403 reports missing scope and changes nothing",
                service.EnsureToken(forbidden, noScope, "abc123") == StorefrontTokenOutcome.MissingScope
                && noScope.StorefrontToken == null && noScope.TokenExpires == null
                && logs.Count == 1 && logs[0].Contains("Storefront API Tokens") && logs[0].Contains("abc123"));

            var appService = new StorefrontTokenService(logs.Add, () => Now, TokenLifetime.App);
            var appApi = new FakeApi();
            var tenDays = new FilterSettings { StorefrontToken = "t", TokenExpires = At(TimeSpan.FromDays(10)) };
            check("app ensure: 10 days left is renewed with 12 months",
                appService.EnsureToken(appApi, tenDays, "abc123") == StorefrontTokenOutcome.Issued
                && tenDays.TokenExpires == TokenLifetime.App.NewExpiry(Now) && appApi.LastRequest.expires_at == TokenLifetime.App.NewExpiry(Now));
            var sixMonths = new FilterSettings { StorefrontToken = "t", TokenExpires = At(TimeSpan.FromDays(180)) };
            check("app ensure: 6 months left is left alone, no new token",
                appService.EnsureToken(appApi, sixMonths, "abc123") == StorefrontTokenOutcome.Unchanged && appApi.TokenCalls == 1);
            check("daily service: 10 days left is left alone (default lifetime unchanged)",
                service.EnsureToken(new FakeApi(), new FilterSettings { StorefrontToken = "t", TokenExpires = At(TimeSpan.FromDays(10)) }, "abc123") == StorefrontTokenOutcome.Unchanged);

            var broken = new FakeApi { Fail = new Exception("boom") };
            check("ensure: other errors are reported, not thrown",
                service.EnsureToken(broken, new FilterSettings(), "abc123") == StorefrontTokenOutcome.Failed);

            // ---- one failing store must not stop the others (daily run loops over stores) ----
            var runDir = Path.Combine(Path.GetTempPath(), "tokenchecks-run-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(runDir);
            try
            {
                var stores = new[] { "forbidden-store", "ok-store" };
                var outcomes = new List<StorefrontTokenOutcome>();
                var uploaded = new List<string>();
                foreach (var id in stores)
                {
                    var file = Path.Combine(runDir, id + ".json");
                    File.WriteAllText(file, JsonConvert.SerializeObject(new FilterSettings { On = true }));
                    var storeApi = id == "forbidden-store"
                        ? new FakeApi { Fail = new BcApiException(HttpStatusCode.Forbidden, "HttpStatus:403") }
                        : new FakeApi();
                    outcomes.Add(service.PublishToken(storeApi, id, file, "dav://" + id, "u", "p", (url, src, user, pass) => uploaded.Add(url)));
                }
                check("run: store without scope fails, next store still gets a token",
                    outcomes[0] == StorefrontTokenOutcome.MissingScope && outcomes[1] == StorefrontTokenOutcome.Issued
                    && uploaded.Count == 1 && uploaded[0] == "dav://ok-store");
            }
            finally
            {
                try { Directory.Delete(runDir, true); } catch { }
            }

            // ---- EnsureTokenInFile (app: 12 months, local file only) ----
            var fdir = Path.Combine(Path.GetTempPath(), "tokenchecks-file-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(fdir);
            try
            {
                var fpath = Path.Combine(fdir, "settings.json");
                var fsvc = new StorefrontTokenService(logs.Add, () => Now, TokenLifetime.App);
                var fapi = new FakeApi();

                check("file: no settings.json is skipped, no API call", fsvc.EnsureTokenInFile(fapi, "s", fpath) == StorefrontTokenOutcome.Skipped && fapi.StoreCalls == 0);

                File.WriteAllText(fpath, JsonConvert.SerializeObject(new FilterSettings
                {
                    On = true, SortingValue = "featured",
                    FiltersViewModels = new List<CheckBoxViewModel> { new CheckBoxViewModel { Text = "Size", IsChecked = false } }
                }));
                check("file: token issued with 12 months into the file",
                    fsvc.EnsureTokenInFile(fapi, "s", fpath) == StorefrontTokenOutcome.Issued
                    && JsonConvert.DeserializeObject<FilterSettings>(File.ReadAllText(fpath)).TokenExpires == TokenLifetime.App.NewExpiry(Now));
                var afterIssue = JsonConvert.DeserializeObject<FilterSettings>(File.ReadAllText(fpath));
                check("file: merchant settings kept", afterIssue.On && afterIssue.SortingValue == "featured" && afterIssue.FiltersViewModels.Count == 1 && !afterIssue.FiltersViewModels[0].IsChecked);
                check("file: reopening does not issue another token", fsvc.EnsureTokenInFile(fapi, "s", fpath) == StorefrontTokenOutcome.Unchanged && fapi.TokenCalls == 1);

                // token with 200 days left (spec) is left alone
                var long200 = JsonConvert.DeserializeObject<FilterSettings>(File.ReadAllText(fpath));
                long200.TokenExpires = At(TimeSpan.FromDays(200));
                File.WriteAllText(fpath, JsonConvert.SerializeObject(long200));
                check("file: 200 days left is not reissued", fsvc.EnsureTokenInFile(fapi, "s", fpath) == StorefrontTokenOutcome.Unchanged && fapi.TokenCalls == 1);

                // 403: file untouched
                long200.TokenExpires = At(TimeSpan.FromDays(10));
                File.WriteAllText(fpath, JsonConvert.SerializeObject(long200));
                var before403 = File.ReadAllText(fpath);
                check("file: 403 reports MissingScope and leaves the file as it was",
                    fsvc.EnsureTokenInFile(new FakeApi { Fail = new BcApiException(HttpStatusCode.Forbidden, "403") }, "s", fpath) == StorefrontTokenOutcome.MissingScope
                    && File.ReadAllText(fpath) == before403 && !File.Exists(fpath + ".new"));

                File.WriteAllText(fpath, "{ not json");
                check("file: corrupt settings.json is Failed, not thrown", fsvc.EnsureTokenInFile(fapi, "s", fpath) == StorefrontTokenOutcome.Failed);
            }
            finally
            {
                try { Directory.Delete(fdir, true); } catch { }
            }

            // ---- PublishToken (local file + upload) ----
            var dir = Path.Combine(Path.GetTempPath(), "tokenchecks-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var path = Path.Combine(dir, "settings.json");
                var uploads = new List<string>();
                string uploadedContent = null;
                Action<string, string, string, string> upload = (url, src, user, pass) =>
                {
                    uploads.Add(url);
                    uploadedContent = File.ReadAllText(src);
                };

                check("publish: no local file is skipped", service.PublishToken(new FakeApi(), "s", path, "dav://x/settings.json", "u", "p", upload) == StorefrontTokenOutcome.Skipped
                    && uploads.Count == 0);

                var original = new FilterSettings
                {
                    On = true,
                    SortingValue = "bestselling",
                    FiltersViewModels = new List<CheckBoxViewModel> { new CheckBoxViewModel { Text = "Color", IsChecked = true }, new CheckBoxViewModel { Text = "Size", IsChecked = false } },
                };
                File.WriteAllText(path, JsonConvert.SerializeObject(original));

                var okApi = new FakeApi();
                var result = service.PublishToken(okApi, "s", path, "dav://x/settings.json", "u", "p", upload);
                var local = JsonConvert.DeserializeObject<FilterSettings>(File.ReadAllText(path));
                var remote = JsonConvert.DeserializeObject<FilterSettings>(uploadedContent);
                check("publish: token issued and uploaded once", result == StorefrontTokenOutcome.Issued && uploads.Count == 1 && uploads[0] == "dav://x/settings.json");
                check("publish: local and uploaded files carry the token", local.StorefrontToken == "new-token-1" && remote.StorefrontToken == "new-token-1" && local.TokenExpires == remote.TokenExpires);
                check("publish: On, SortingValue and checkboxes unchanged",
                    local.On && local.SortingValue == "bestselling" && local.FiltersViewModels.Count == 2
                    && local.FiltersViewModels[0].Text == "Color" && local.FiltersViewModels[0].IsChecked
                    && local.FiltersViewModels[1].Text == "Size" && !local.FiltersViewModels[1].IsChecked);
                check("publish: no temp file left behind", !File.Exists(path + ".new"));

                uploads.Clear();
                var again = service.PublishToken(okApi, "s", path, "dav://x/settings.json", "u", "p", upload);
                check("publish: valid token is not reissued or reuploaded", again == StorefrontTokenOutcome.Unchanged && uploads.Count == 0 && okApi.TokenCalls == 1);

                // upload failure must leave the local file as it was, so the next run retries
                File.WriteAllText(path, JsonConvert.SerializeObject(original));
                var before = File.ReadAllText(path);
                var failing = service.PublishToken(new FakeApi(), "s", path, "dav://x/settings.json", "u", "p",
                    (url, src, user, pass) => { throw new Exception("401 Unauthorized"); });
                check("publish: failed upload keeps local file for retry", failing == StorefrontTokenOutcome.Failed && File.ReadAllText(path) == before && !File.Exists(path + ".new"));
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }
    }
}
