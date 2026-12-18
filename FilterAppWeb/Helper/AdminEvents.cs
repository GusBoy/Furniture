#if NETCOREAPP
// Also compiled into the .NET 10 specs (OrangeFilters.Analytics.Specs), which post exactly these bodies to the ingest.
#nullable disable
#pragma warning disable // the app's code style (C# 7.3), not the analyzers of the .NET 10 projects
#endif
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace FilterAppWeb.Helper
{
    /// <summary>
    /// The bodies of POST /a (openspec/changes/filter-analytics, design decisions 8 and 23): which admin events an action of the app makes
    /// and what they carry. No e-mail, no name, no credentials: the user goes as the BigCommerce user ID, which the ingest turns into
    /// user_hash, and settings snapshots leave without their token fields. Pure: <see cref="AdminTracker"/> sends what this builds.
    /// </summary>
    public static class AdminEvents
    {
        // a settings field whose name holds any of these never leaves the app (the ingest drops them too)
        private static readonly string[] Forbidden = { "token", "secret", "password", "email", "mail" };

        /// <summary>What the ingest keeps of the store: its domain and analytics settings. Null domain: nothing to report.</summary>
        public static JObject Shop(string domain, string mode, string key, double? sample)
        {
            if (string.IsNullOrWhiteSpace(domain)) return null;
            var shop = new JObject { ["domain"] = domain.Trim(), ["mode"] = string.IsNullOrWhiteSpace(mode) ? "off" : mode.Trim().ToLowerInvariant() };
            if (!string.IsNullOrWhiteSpace(key)) shop["key"] = key.Trim();
            if (sample.HasValue) shop["sample"] = sample.Value;
            return shop;
        }

        public static JObject Installed(string store, string user, JObject shop) { return Event("app_installed", store, user, shop); }

        public static JObject Uninstalled(string store) { return Event("app_uninstalled", store, null, null); }

        /// <summary>The app opened: app_opened, and settings_viewed with ready = false when the store has no settings file yet.</summary>
        public static List<JObject> Opened(string store, string user, bool settingsReady, JObject shop)
        {
            var viewed = Event("settings_viewed", store, user, shop);
            viewed["props"] = new JObject { ["ready"] = settingsReady };
            return new List<JObject> { Event("app_opened", store, user, shop), viewed };
        }

        /// <summary>
        /// A successful save: settings_saved with both snapshots (the ingest works out what changed), and analytics_mode_changed when
        /// the mode is not what it was. <paramref name="beforeJson"/> is null for a store saving for the first time.
        /// </summary>
        public static List<JObject> Saved(string store, string user, string beforeJson, string afterJson, JObject shop)
        {
            var before = Snapshot(beforeJson);
            var after = Snapshot(afterJson) ?? new JObject();
            var saved = Event("settings_saved", store, user, shop);
            saved["before"] = before;
            saved["after"] = after;
            var events = new List<JObject> { saved };

            var from = ModeOf(before);
            var to = ModeOf(after);
            if (from != to)
            {
                var changed = Event("analytics_mode_changed", store, user, shop);
                changed["props"] = new JObject { ["from"] = from, ["to"] = to };
                events.Add(changed);
            }

            return events;
        }

        /// <summary>
        /// The mode was changed by a request from the console (task 5.3.1), not by the settings form: analytics_mode_changed with
        /// by = <paramref name="by"/>. The shop carries the new mode and sample, so the ingest updates the store.
        /// </summary>
        public static JObject ModeChanged(string store, string from, string to, string by, JObject shop)
        {
            var changed = Event("analytics_mode_changed", store, null, shop);
            changed["props"] = new JObject { ["from"] = from, ["to"] = to, ["by"] = by };
            return changed;
        }

        /// <summary>A save that did not go through; <paramref name="reason"/> is "synonyms" or "exception".</summary>
        public static JObject SaveFailed(string store, string user, string reason, JObject shop)
        {
            var failed = Event("settings_save_failed", store, user, shop);
            failed["props"] = new JObject { ["reason"] = reason };
            return failed;
        }

        public static JObject TokenProblem(string store, string reason, JObject shop)
        {
            var problem = Event("token_problem", store, null, shop);
            problem["props"] = new JObject { ["reason"] = reason == null || reason.Length <= 60 ? reason : reason.Substring(0, 60) };
            return problem;
        }

        /// <summary>
        /// The store's catalog as the feed generator counted it (task 5.7): catalog_reported with the products in all and, per visible
        /// category, its ID, name and visible products. No shop: the generator does not know the analytics settings, and the ingest
        /// writes it only for a store it already has.
        /// </summary>
        public static JObject CatalogReported(string store, int products, IEnumerable<CategoryCount> categories)
        {
            var reported = Event("catalog_reported", store, null, null);
            reported["catalog"] = new JObject
            {
                ["products"] = products,
                ["categories"] = new JArray((categories ?? Enumerable.Empty<CategoryCount>())
                    .Select(c => new JObject { ["id"] = c.Id, ["name"] = c.Name, ["products"] = c.Products })),
            };
            return reported;
        }

        /// <summary>The settings form was changed and its tab closed without saving (sent by the form through the app).</summary>
        public static JObject LeftUnsaved(string store, string user, JObject shop) { return Event("settings_left_unsaved", store, user, shop); }

        /// <summary>settings.json as it may leave the app: parsed, without credential fields at any depth. Null for no file or a broken one.</summary>
        public static JObject Snapshot(string settingsJson)
        {
            if (string.IsNullOrWhiteSpace(settingsJson)) return null;
            try
            {
                var parsed = JToken.Parse(settingsJson) as JObject;
                return parsed == null ? null : (JObject)Clean(parsed);
            }
            catch (Newtonsoft.Json.JsonException)
            {
                return null;
            }
        }

        private static JObject Event(string name, string store, string user, JObject shop)
        {
            var e = new JObject { ["name"] = name, ["store"] = (store ?? "").Trim().ToLowerInvariant() };
            if (!string.IsNullOrWhiteSpace(user)) e["user"] = user.Trim();
            if (shop != null) e["shop"] = shop.DeepClone();
            return e;
        }

        private static string ModeOf(JObject settings)
        {
            var mode = settings == null ? null : (string)(settings["AnalyticsMode"] as JValue);
            mode = (mode ?? "").Trim().ToLowerInvariant();
            return mode == "counts" || mode == "full" ? mode : "off";
        }

        private static JToken Clean(JToken token)
        {
            var o = token as JObject;
            if (o != null)
            {
                return new JObject(o.Properties()
                    .Where(p => !Forbidden.Any(f => p.Name.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0))
                    .Select(p => new JProperty(p.Name, Clean(p.Value))));
            }

            var a = token as JArray;
            return a != null ? new JArray(a.Select(Clean)) : token.DeepClone();
        }
    }

    /// <summary>One category of a catalog report: its BigCommerce ID, its name and how many visible products it has.</summary>
    public sealed class CategoryCount
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int Products { get; set; }
    }
}
