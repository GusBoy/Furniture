using System;
using System.Collections.Generic;
using System.Linq;
using BigCommerceAPI;
using BigCommerceAPI.Data.Script;
using FurnitureCommon.Filters;
using FurnitureService.Filter;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace FurnitureService.Checks
{
    /// <summary>
    /// Tasks 4.1 and 4.2 of openspec/changes/filter-analytics: the store's analytics mode in settings.json, the <c>analytics</c> block of the
    /// page config and the consent tag. Scenarios of features/consent-modes.feature: "Конфиг и теги по режиму", "Повторная публикация ничего
    /// не меняет", "Удаление приложения снимает тег согласия", "Старые настройки читаются как off", "Новая установка получает counts".
    /// </summary>
    internal static class AnalyticsSettingsChecks
    {
        private const string Endpoint = "https://events.example.com/e";
        private const string Url = "https://app.example.com/filters/orange-filters-1.9.0.js";

        /// <summary>A Script Manager of one API client that remembers every field the app sends.</summary>
        private class Scripts : IScriptApi
        {
            public readonly List<Data> Tags = new List<Data>();
            public int Adds, Updates, Deletes;

            public Data FindScript(string name) { return ScriptLookup.FindByName(Tags, name); }

            public ScriptReturn AddScript(Script s)
            {
                Adds++;
                var d = new Data
                {
                    name = s.name, uuid = "u" + Adds, html = s.html, src = s.src, location = s.location, kind = s.kind,
                    visibility = s.visibility, consent_category = s.consent_category, auto_uninstall = s.auto_uninstall,
                };
                Tags.Add(d);
                return new ScriptReturn { data = d };
            }

            public ScriptReturn UpdateScript(string uuid, Script s)
            {
                Updates++;
                var d = Tags.Single(t => t.uuid == uuid);
                if (s.html != null) d.html = s.html;
                if (s.src != null) d.src = s.src;
                return new ScriptReturn { data = d };
            }

            public void DeleteScriptByUuid(string uuid)
            {
                Deletes++;
                Tags.Remove(Tags.Single(t => t.uuid == uuid));
            }

            public int Writes { get { return Adds + Updates + Deletes; } }
        }

        private static FilterSettings Store(string mode, string key = "k-orange5-0123456789ab")
        {
            return new FilterSettings
            {
                On = true,
                SortingValue = "featured",
                FiltersViewModels = new List<CheckBoxViewModel>(),
                AnalyticsMode = mode,
                AnalyticsKey = key,
            };
        }

        private static JObject Config(FilterSettings settings, string endpoint = Endpoint)
        {
            return JObject.Parse(FilterConfigPublisher.BuildConfigJson(settings, "1.9.0", null, endpoint));
        }

        public static void Run(Action<string, bool> check)
        {
            // Scenario Outline "Конфиг и теги по режиму"
            check("analytics: off has no analytics block", Config(Store("off"))["analytics"] == null);
            var counts = (JObject)Config(Store("counts"))["analytics"];
            check("analytics: counts has the block with mode, key and endpoint",
                counts != null && (string)counts["mode"] == "counts" && (string)counts["key"] == "k-orange5-0123456789ab" && (string)counts["endpoint"] == Endpoint);
            var full = (JObject)Config(Store("full"))["analytics"];
            check("analytics: full has the block with mode full", full != null && (string)full["mode"] == "full");
            check("analytics: the block holds only mode, key, endpoint (and sample when set)",
                full.Properties().Select(p => p.Name).OrderBy(n => n).SequenceEqual(new[] { "endpoint", "key", "mode" }));

            var sampled = Store("counts");
            sampled.AnalyticsSample = 0.25;
            check("analytics: a sample rate reaches the block", (double)Config(sampled)["analytics"]["sample"] == 0.25);

            check("analytics: without an endpoint in the server settings there is no block", Config(Store("full"), endpoint: null)["analytics"] == null);
            check("analytics: an endpoint that is not https gives no block", Config(Store("full"), endpoint: "http://events.example.com/e")["analytics"] == null);
            check("analytics: without a key there is no block", Config(Store("full", key: null))["analytics"] == null);
            check("analytics: an unknown mode reads as off", Config(Store("everything"))["analytics"] == null);
            check("analytics: the mode is read whatever its case and spaces", (string)Config(Store(" Full "))["analytics"]["mode"] == "full");
            var hostile = Store("counts", key: "</script><script>alert(1)</script>");
            check("analytics: a hand-edited key cannot close the script tag",
                !FilterConfigPublisher.BuildConfigHtml(hostile, "1.9.0", null, Endpoint).Contains("</script><script>alert"));

            foreach (var mode in new[] { "off", "counts", "full" })
            {
                var api = new Scripts();
                var result = new FilterConfigPublisher().Publish(api, Store(mode), "1.9.0", Url, createIfMissing: true, analyticsEndpoint: Endpoint);
                var tag = api.FindScript("OrangeFilterAnalytics");
                if (mode == "full")
                {
                    check("consent tag: full publishes OrangeFilterAnalytics in the analytics category",
                        result.Consent == TagAction.Created && tag != null && tag.consent_category == "analytics" && tag.kind == "script_tag"
                        && tag.html == "<script>window.OrangeFiltersAnalyticsConsent=true</script>" && tag.visibility == "storefront" && tag.auto_uninstall);
                    check("consent tag: the config and the script keep the essential category",
                        api.FindScript("OrangeFilterConfig").consent_category == "essential" && api.FindScript("OrangeFilter").consent_category == "essential");
                }
                else
                {
                    check("consent tag: " + mode + " has no OrangeFilterAnalytics tag", tag == null && api.Tags.Count == 2 && result.Consent == TagAction.Unchanged);
                }
            }

            // Switching away from full takes the tag off; switching back puts it on again.
            var store = new Scripts();
            var publisher = new FilterConfigPublisher();
            publisher.Publish(store, Store("full"), "1.9.0", Url, createIfMissing: true, analyticsEndpoint: Endpoint);
            var toCounts = publisher.Publish(store, Store("counts"), "1.9.0", Url, createIfMissing: false, analyticsEndpoint: Endpoint);
            check("consent tag: full → counts removes it", toCounts.Consent == TagAction.Removed && store.FindScript("OrangeFilterAnalytics") == null);
            var toFull = publisher.Publish(store, Store("full"), "1.9.0", Url, createIfMissing: false, analyticsEndpoint: Endpoint);
            check("consent tag: counts → full on an installed store adds it back", toFull.Consent == TagAction.Created && store.FindScript("OrangeFilterAnalytics") != null);
            var toOff = publisher.Publish(store, Store("off"), "1.9.0", Url, createIfMissing: false, analyticsEndpoint: Endpoint);
            check("consent tag: full → off removes it", toOff.Consent == TagAction.Removed && store.FindScript("OrangeFilterAnalytics") == null);
            var noEndpoint = new Scripts();
            publisher.Publish(noEndpoint, Store("full"), "1.9.0", Url, createIfMissing: true, analyticsEndpoint: null);
            check("consent tag: full without an endpoint publishes no consent tag (nothing is collected)", noEndpoint.FindScript("OrangeFilterAnalytics") == null);

            // A store still on the old script: no tags of ours, a save creates none.
            var oldStore = new Scripts();
            var old = publisher.Publish(oldStore, Store("full"), "1.9.0", Url, createIfMissing: false, analyticsEndpoint: Endpoint);
            check("consent tag: an old-script store gets no consent tag on a save", old.Consent == TagAction.SkippedMissing && oldStore.Tags.Count == 0);

            // Scenario "Повторная публикация ничего не меняет"
            var again = new Scripts();
            publisher.Publish(again, Store("full"), "1.9.0", Url, createIfMissing: true, analyticsEndpoint: Endpoint);
            var writes = again.Writes;
            var repeat = publisher.Publish(again, Store("full"), "1.9.0", Url, createIfMissing: true, analyticsEndpoint: Endpoint);
            check("repeat: publishing full again writes nothing",
                again.Writes == writes && repeat.Config == TagAction.Unchanged && repeat.Main == TagAction.Unchanged && repeat.Consent == TagAction.Unchanged);
            var offTwice = new Scripts();
            publisher.Publish(offTwice, Store("counts"), "1.9.0", Url, createIfMissing: true, analyticsEndpoint: Endpoint);
            writes = offTwice.Writes;
            publisher.Publish(offTwice, Store("counts"), "1.9.0", Url, createIfMissing: true, analyticsEndpoint: Endpoint);
            check("repeat: publishing counts again writes nothing", offTwice.Writes == writes);

            // Scenario "Удаление приложения снимает тег согласия"
            var removed = FilterConfigPublisher.RemoveTags(again);
            check("uninstall: the consent tag goes with the other two",
                again.Tags.Count == 0 && removed.OrderBy(n => n).SequenceEqual(new[] { "OrangeFilter", "OrangeFilterAnalytics", "OrangeFilterConfig" }));

            // Scenario "Старые настройки читаются как off"
            const string legacy = "{\"FiltersViewModels\":[],\"SortingValue\":\"featured\",\"StoreId\":\"123\",\"On\":true}";
            var old1 = JsonConvert.DeserializeObject<FilterSettings>(legacy);
            check("settings: a file without the analytics fields reads as off", old1.CurrentAnalyticsMode() == "off" && old1.AnalyticsKey == null && old1.AnalyticsSample == null);
            check("settings: and its page config has no analytics block", Config(old1)["analytics"] == null);
            var roundTrip = JsonConvert.DeserializeObject<FilterSettings>(JsonConvert.SerializeObject(Store("full")));
            check("settings: mode and key survive the settings file", roundTrip.CurrentAnalyticsMode() == "full" && roundTrip.AnalyticsKey == "k-orange5-0123456789ab");

            // Scenario "Новая установка получает counts"
            var fresh = JsonConvert.DeserializeObject<FilterSettings>(JsonConvert.SerializeObject(FilterSettings.ForNewStore("123")));
            check("new store: mode counts", fresh.CurrentAnalyticsMode() == "counts");
            check("new store: a 22-character URL-safe key", fresh.AnalyticsKey != null && fresh.AnalyticsKey.Length == 22
                && fresh.AnalyticsKey.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_'));
            check("new store: two installs get different keys", FilterSettings.ForNewStore("1").AnalyticsKey != FilterSettings.ForNewStore("2").AnalyticsKey);
            check("new store: filters still off, so the page collects nothing until the first save", !fresh.On);

            // Task 4.4: the mode switch of the settings form (scenario "Смена режима записывается" checks the event on the ingest side)
            var form = JsonConvert.DeserializeObject<FilterSettings>(legacy);
            check("form: an old store switched to counts changes", form.ApplyAnalyticsMode("counts") && form.CurrentAnalyticsMode() == "counts");
            check("form: and gets its ingest key then", form.AnalyticsKey != null && form.AnalyticsKey.Length == 22);
            var key = form.AnalyticsKey;
            check("form: counts to full keeps the key", form.ApplyAnalyticsMode(" Full ") && form.AnalyticsMode == "full" && form.AnalyticsKey == key);
            check("form: the same mode again is no change", !form.ApplyAnalyticsMode("full") && form.AnalyticsKey == key);
            check("form: off keeps the key for a later switch back", form.ApplyAnalyticsMode("off") && form.CurrentAnalyticsMode() == "off" && form.AnalyticsKey == key);
            check("form: a form without the field keeps the mode", !form.ApplyAnalyticsMode(null) && form.CurrentAnalyticsMode() == "off");
            check("form: an unknown value keeps the mode", !form.ApplyAnalyticsMode("everything") && form.CurrentAnalyticsMode() == "off");
            var offOld = JsonConvert.DeserializeObject<FilterSettings>(legacy);
            check("form: an old store left at off gets no key", !offOld.ApplyAnalyticsMode("off") && offOld.AnalyticsKey == null);
        }
    }
}
