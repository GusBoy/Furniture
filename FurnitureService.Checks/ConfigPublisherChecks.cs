using System;
using System.Collections.Generic;
using System.Linq;
using BigCommerceAPI;
using BigCommerceAPI.Data.Script;
using FurnitureCommon.Filters;
using FurnitureService.Filter;
using Newtonsoft.Json.Linq;

namespace FurnitureService.Checks
{
    internal static class ConfigPublisherChecks
    {
        /// <summary>A Script Manager of one API client: it lists only the tags this client created.</summary>
        private class FakeScripts : IScriptApi
        {
            public readonly List<Data> Tags = new List<Data>();
            public int Adds, Updates, Deletes;
            public string FailDeleteOf;

            public void DeleteScriptByUuid(string uuid)
            {
                var tag = Tags.Single(t => t.uuid == uuid);
                if (tag.name == FailDeleteOf) throw new InvalidOperationException("503");
                Deletes++;
                Tags.Remove(tag);
            }

            public Data FindScript(string name)
            {
                return ScriptLookup.FindByName(Tags, name);
            }

            public ScriptReturn AddScript(Script s)
            {
                Adds++;
                var d = new Data { name = s.name, uuid = "u" + Adds, html = s.html, src = s.src, location = s.location, kind = s.kind, visibility = s.visibility };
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
        }

        /// <summary>The JSON object inside a published config tag.</summary>
        private static JObject ParseConfig(string tagHtml)
        {
            const string prefix = "<script>window.OrangeFiltersConfig=";
            var end = tagHtml.IndexOf(FilterConfigPublisher.LoadingMarker, StringComparison.Ordinal);
            return JObject.Parse(tagHtml.Substring(prefix.Length, end - prefix.Length));
        }

        private static FilterSettings Settings()
        {
            return new FilterSettings
            {
                On = true,
                SortingValue = "featured",
                StorefrontToken = "tok.en",
                TokenExpires = 1800000000L,
                ChannelId = 1,
                FiltersViewModels = new List<CheckBoxViewModel>
                {
                    new CheckBoxViewModel { Text = "Category", IsChecked = true },
                    new CheckBoxViewModel { Text = "Size", IsChecked = false },
                    new CheckBoxViewModel { Text = "Color", IsChecked = true },
                },
                RangesViewModels = new List<CheckBoxViewModel>
                {
                    new CheckBoxViewModel { Text = "Price", IsChecked = true },
                    new CheckBoxViewModel { Text = "Depth ", IsChecked = true },
                    new CheckBoxViewModel { Text = "Width", IsChecked = false },
                },
            };
        }

        public static void Run(Action<string, bool> check)
        {
            const string url = "https://app.example.com/filters/orange-filters-1.4.0.js";

            // ---- config content ----
            var json = JObject.Parse(FilterConfigPublisher.BuildConfigJson(Settings(), "1.4.0"));
            check("config: exactly On, hiddenFacets, ranges, sorting, synonyms, feedsUrl and version (the settings carry a token, none reaches the page)",
                string.Join(",", ((JObject)json).Properties().Select(p => p.Name)) == "On,hiddenFacets,ranges,sorting,synonyms,feedsUrl,version"
                && (bool)json["On"] && (string)json["sorting"] == "featured" && (string)json["version"] == "1.4.0");
            check("config: no token, expiry or channel, under any name",
                json["token"] == null && json["tokenExpires"] == null && json["channelId"] == null && !FilterConfigPublisher.BuildConfigHtml(Settings(), "1.4.0").Contains("tok.en"));
            check("config: the feeds address is the store's own folder unless another is given",
                (string)json["feedsUrl"] == "/content/OrangeFilters/feeds"
                && (string)JObject.Parse(FilterConfigPublisher.BuildConfigJson(Settings(), "1.4.0", " https://cdn.example.test/feeds "))["feedsUrl"] == "https://cdn.example.test/feeds");
            check("config: hiddenFacets lists only the unticked facets", json["hiddenFacets"].Select(x => (string)x).SequenceEqual(new[] { "Size" }));
            check("config: the old whitelist key is gone", json["facets"] == null);
            check("config: only ticked ranges, names trimmed", json["ranges"].Select(x => (string)x).SequenceEqual(new[] { "Price", "Depth" }));

            var noList = new FilterSettings { On = true };
            var noListJson = JObject.Parse(FilterConfigPublisher.BuildConfigJson(noList, "1"));
            check("config: a store without a facet list hides nothing, no ranges means none",
                noListJson["hiddenFacets"].Type == JTokenType.Array && ((JArray)noListJson["hiddenFacets"]).Count == 0 && ((JArray)noListJson["ranges"]).Count == 0);

            var allTicked = Settings();
            foreach (var f in allTicked.FiltersViewModels) f.IsChecked = true;
            check("config: everything ticked hides nothing", ((JArray)JObject.Parse(FilterConfigPublisher.BuildConfigJson(allTicked, "1"))["hiddenFacets"]).Count == 0);

            var noneTicked = Settings();
            foreach (var f in noneTicked.FiltersViewModels) f.IsChecked = false;
            check("config: a facet list with nothing ticked hides all of its facets",
                JObject.Parse(FilterConfigPublisher.BuildConfigJson(noneTicked, "1"))["hiddenFacets"].Select(x => (string)x).SequenceEqual(new[] { "Category", "Size", "Color" }));

            // ---- search suggestions (storefront-search-suggestions) ----
            var noSuggestions = JObject.Parse(FilterConfigPublisher.BuildConfigJson(Settings(), "1"));
            check("suggestions: a store without the switch has no searchSuggestions in its tag",
                noSuggestions["searchSuggestions"] == null && !FilterConfigPublisher.BuildConfigHtml(Settings(), "1").Contains("searchSuggestions"));
            var oldSettingsFile = Newtonsoft.Json.JsonConvert.DeserializeObject<FilterSettings>("{\"On\":true,\"SortingValue\":\"featured\",\"StoreId\":\"x\"}");
            check("suggestions: a settings file from before the field reads false, and its tag has no field",
                !oldSettingsFile.SearchSuggestions && JObject.Parse(FilterConfigPublisher.BuildConfigJson(oldSettingsFile, "1"))["searchSuggestions"] == null);
            var suggestionsOn = Settings();
            suggestionsOn.SearchSuggestions = true;
            var onRoundTrip = Newtonsoft.Json.JsonConvert.DeserializeObject<FilterSettings>(Newtonsoft.Json.JsonConvert.SerializeObject(suggestionsOn));
            var onJson = FilterConfigPublisher.BuildConfigJson(suggestionsOn, "1");
            check("suggestions: the switch survives the settings file and the tag carries \"searchSuggestions\":true on every publication",
                onRoundTrip.SearchSuggestions && onJson.Contains("\"searchSuggestions\":true") && (bool)JObject.Parse(onJson)["searchSuggestions"]
                && (bool)ParseConfig(FilterConfigPublisher.BuildConfigHtml(suggestionsOn, "1"))["searchSuggestions"]);
            var suggestionsOff = Settings();
            suggestionsOff.SearchSuggestions = false;
            check("suggestions: switched off again, the field is gone from the tag", JObject.Parse(FilterConfigPublisher.BuildConfigJson(suggestionsOff, "1"))["searchSuggestions"] == null);

            // ---- search synonyms (storefront-fuzzy-search) ----
            const string legacySettings = "{\"FiltersViewModels\":[{\"Id\":0,\"Text\":\"Size\",\"IsChecked\":false}],\"SortingValue\":\"featured\",\"StoreId\":\"v6qnks6i43\",\"On\":true,"
                + "\"RangesViewModels\":[{\"Id\":1,\"Text\":\"Price\",\"IsChecked\":true}],\"StorefrontToken\":null,\"TokenExpires\":null,\"ChannelId\":null}";
            var legacy = Newtonsoft.Json.JsonConvert.DeserializeObject<FilterSettings>(legacySettings);
            var legacyJson = JObject.Parse(FilterConfigPublisher.BuildConfigJson(legacy, "1"));
            check("synonyms: a settings file from before the field loads with null, its config has an empty synonyms array",
                legacy.SearchSynonyms == null && legacy.On && legacy.FiltersViewModels.Count == 1
                && legacyJson["synonyms"].Type == JTokenType.Array && ((JArray)legacyJson["synonyms"]).Count == 0);
            var withSynonyms = Settings();
            withSynonyms.SearchSynonyms = "Couch, sofa, loveseat\nnightstand, bedside table\nalone";
            var synonymsRoundTrip = Newtonsoft.Json.JsonConvert.DeserializeObject<FilterSettings>(Newtonsoft.Json.JsonConvert.SerializeObject(withSynonyms));
            check("synonyms: the merchant's text survives the settings file as typed", synonymsRoundTrip.SearchSynonyms == withSynonyms.SearchSynonyms);
            var synonymsJson = JObject.Parse(FilterConfigPublisher.BuildConfigJson(withSynonyms, "1"));
            check("synonyms: the groups reach the config as an array of arrays of lower-case words",
                synonymsJson["synonyms"].ToString(Newtonsoft.Json.Formatting.None) == "[[\"couch\",\"sofa\",\"loveseat\"],[\"nightstand\",\"bedside table\"]]");
            var hostileSynonyms = Settings();
            hostileSynonyms.SearchSynonyms = "sofa, </script><script>alert(1)</script>, a&b";
            var hostileHtml = FilterConfigPublisher.BuildConfigHtml(hostileSynonyms, "1");
            check("synonyms: a word with </script> cannot close the tag and survives parsing",
                hostileHtml.IndexOf("</script>", StringComparison.OrdinalIgnoreCase) == hostileHtml.Length - "</script>".Length
                && (string)ParseConfig(hostileHtml)["synonyms"][0][1] == "</script><script>alert(1)</script>" && (string)ParseConfig(hostileHtml)["synonyms"][0][2] == "a&b");
            var tooMany = Settings();
            tooMany.SearchSynonyms = string.Join("\n", Enumerable.Range(1, 250).Select(i => "a" + i + ", b" + i));
            check("synonyms: a hand-edited file over the limit publishes at most 200 groups",
                ((JArray)JObject.Parse(FilterConfigPublisher.BuildConfigJson(tooMany, "1"))["synonyms"]).Count == 200);
            var synonymsApi = new FakeScripts();
            var synonymsPublisher = new FilterConfigPublisher();
            synonymsPublisher.Publish(synonymsApi, Settings(), "1.6.0", url, createIfMissing: true);
            var changedSynonyms = Settings(); changedSynonyms.SearchSynonyms = "couch, sofa";
            var synonymsSave = synonymsPublisher.Publish(synonymsApi, changedSynonyms, "1.6.0", url, createIfMissing: false);
            var synonymsAgain = synonymsPublisher.Publish(synonymsApi, changedSynonyms, "1.6.0", url, createIfMissing: false);
            check("synonyms: changing them rewrites the config tag (Updated), the same synonyms again write nothing",
                synonymsSave.Config == TagAction.Updated && synonymsSave.Main == TagAction.Unchanged && synonymsAgain.Config == TagAction.Unchanged
                && ParseConfig(synonymsApi.Tags[0].html)["synonyms"].ToString(Newtonsoft.Json.Formatting.None) == "[[\"couch\",\"sofa\"]]");

            var off = Settings(); off.On = false; off.StorefrontToken = null; off.TokenExpires = null;
            var offJson = JObject.Parse(FilterConfigPublisher.BuildConfigJson(off, "1"));
            check("config: filters off is expressed, not dropped", !(bool)offJson["On"] && (string)offJson["feedsUrl"] != null);

            // ---- safe inside <script> ----
            var nasty = Settings();
            nasty.FiltersViewModels[0].Text = "</script><script>alert(1)</script>";
            nasty.FiltersViewModels[0].IsChecked = false; // hidden facets are the ones that reach the config
            nasty.SortingValue = "a\u2028b&c";
            var html = FilterConfigPublisher.BuildConfigHtml(nasty, "1");
            check("html: nothing in the data can close the script tag",
                html.StartsWith("<script>window.OrangeFiltersConfig=") && html.EndsWith(";</script>")
                && html.IndexOf("</script>", StringComparison.OrdinalIgnoreCase) == html.Length - "</script>".Length
                && !html.Contains("\u2028"));
            var roundTrip = ParseConfig(html);
            check("html: the hostile text survives intact after parsing", (string)roundTrip["hiddenFacets"][0] == "</script><script>alert(1)</script>" && (string)roundTrip["sorting"] == "a\u2028b&c");

            // ---- a freshly installed store, no generator involved ----
            var fresh = FilterSettings.ForNewStore("store-new");
            var freshRoundTrip = Newtonsoft.Json.JsonConvert.DeserializeObject<FilterSettings>(Newtonsoft.Json.JsonConvert.SerializeObject(fresh));
            check("new store: defaults survive the settings file (sorting, ranges, sorting choices, filters off)",
                freshRoundTrip.StoreId == "store-new" && freshRoundTrip.SortingValue == "featured" && !freshRoundTrip.On
                && freshRoundTrip.RangesViewModels.Count == 5 && freshRoundTrip.RangesViewModels.All(r => r.IsChecked) && freshRoundTrip.RatingList.Count == 6);
            check("new store: the facet list is empty, not missing (the form needs it non-null)", freshRoundTrip.FiltersViewModels != null && freshRoundTrip.FiltersViewModels.Count == 0);
            var freshJson = JObject.Parse(FilterConfigPublisher.BuildConfigJson(fresh, "1"));
            check("new store: its page config hides nothing and keeps filters off until the first save",
                !(bool)freshJson["On"] && ((JArray)freshJson["hiddenFacets"]).Count == 0 && ((JArray)freshJson["ranges"]).Count == 5);

            // ---- script url ----
            check("url: base and version are joined once", FilterConfigPublisher.ScriptUrl("https://app.example.com/filters/", "1.4.0") == url
                && FilterConfigPublisher.ScriptUrl("https://app.example.com/filters", " 1.4.0 ") == url);
            bool threw = false;
            try { FilterConfigPublisher.ScriptUrl("", "1"); } catch (ArgumentException) { threw = true; }
            check("url: empty base is rejected", threw);

            // ---- install: both tags are created, config first, with the right placement ----
            var api = new FakeScripts();
            var publisher = new FilterConfigPublisher();
            var created = publisher.Publish(api, Settings(), "1.4.0", url, createIfMissing: true);
            check("install: both tags created", created.Config == TagAction.Created && created.Main == TagAction.Created && api.Tags.Count == 2);
            check("install: config tag first, inline in head", api.Tags[0].name == "OrangeFilterConfig" && api.Tags[0].location == "head" && api.Tags[0].kind == "script_tag"
                && api.Tags[0].html.Contains("window.OrangeFiltersConfig="));
            check("install: script tag in footer pointing at the version", api.Tags[1].name == "OrangeFilter" && api.Tags[1].location == "footer" && api.Tags[1].kind == "src" && api.Tags[1].src == url);

            // ---- merchant saves: new settings ----
            var saved = Settings();
            saved.FiltersViewModels[0].IsChecked = false;
            var update = publisher.Publish(api, saved, "1.4.0", url, createIfMissing: false);
            var after = ParseConfig(api.Tags[0].html);
            check("save: config tag updated, script tag left alone", update.Config == TagAction.Updated && update.Main == TagAction.Unchanged && api.Updates == 1);
            check("save: new settings, still no token", after["hiddenFacets"].Select(x => (string)x).SequenceEqual(new[] { "Category", "Size" }) && after["token"] == null && (string)after["feedsUrl"] == "/content/OrangeFilters/feeds");

            // ---- a new token in the settings: nothing changes on the page ----
            var renewed = Settings();
            renewed.StorefrontToken = "new.token"; renewed.TokenExpires = 1900000000L;
            renewed.FiltersViewModels[0].IsChecked = false; // the settings from the previous save
            var tokenRun = publisher.Publish(api, renewed, "1.4.0", url, createIfMissing: false);
            var afterToken = ParseConfig(api.Tags[0].html);
            check("token: a renewed token in the settings is not published, the tag stays as it was",
                tokenRun.Config == TagAction.Unchanged && !api.Tags[0].html.Contains("new.token") && afterToken["token"] == null
                && afterToken["hiddenFacets"].Select(x => (string)x).SequenceEqual(new[] { "Category", "Size" }));

            // ---- nothing changed: no write ----
            var updatesBefore = api.Updates; var addsBefore = api.Adds;
            var same = publisher.Publish(api, renewed, "1.4.0", url, createIfMissing: true);
            check("repeat: identical content writes nothing", same.Config == TagAction.Unchanged && same.Main == TagAction.Unchanged && api.Updates == updatesBefore && api.Adds == addsBefore);

            // ---- new version: only the script address changes ----
            var v2 = publisher.Publish(api, renewed, "1.5.0", FilterConfigPublisher.ScriptUrl("https://app.example.com/filters", "1.5.0"), createIfMissing: false);
            check("version: script tag moves to the new file, config carries the new version",
                v2.Main == TagAction.Updated && api.Tags[1].src.EndsWith("orange-filters-1.5.0.js") && v2.Config == TagAction.Updated && api.Tags[0].html.Contains("\"version\":\"1.5.0\""));

            // ---- a store still on the old script: its tag is invisible, nothing may be created on a plain save ----
            var oldStore = new FakeScripts(); // the generator's OrangeFilter tag belongs to another client and is not listed
            var skipped = publisher.Publish(oldStore, Settings(), "1.4.0", url, createIfMissing: false);
            check("old-script store: a save creates no tags (no second client on the page)",
                skipped.Config == TagAction.SkippedMissing && skipped.Main == TagAction.SkippedMissing && oldStore.Adds == 0 && oldStore.Tags.Count == 0);

            // ---- uninstall: both tags go, nothing else ----
            var gone = new FakeScripts();
            publisher.Publish(gone, Settings(), "1.4.0", url, createIfMissing: true);
            gone.AddScript(new Script { name = "OrangeFilterConfigBackup", html = "x" }); // similar name, not ours
            gone.AddScript(new Script { name = "Jquery", src = "https://x/j.js" });
            var removed = FilterConfigPublisher.RemoveTags(gone);
            check("uninstall: both app tags removed", removed.Count == 2 && gone.FindScript("OrangeFilter") == null && gone.FindScript("OrangeFilterConfig") == null);
            check("uninstall: tags with similar names and other scripts are left alone", gone.Tags.Select(t => t.name).OrderBy(n => n).SequenceEqual(new[] { "Jquery", "OrangeFilterConfigBackup" }));
            check("uninstall: nothing to remove is not an error", FilterConfigPublisher.RemoveTags(new FakeScripts()).Count == 0 && FilterConfigPublisher.RemoveTags(gone).Count == 0);

            var stubborn = new FakeScripts();
            publisher.Publish(stubborn, Settings(), "1.4.0", url, createIfMissing: true);
            stubborn.FailDeleteOf = "OrangeFilter";
            bool deleteFailed = false;
            try { FilterConfigPublisher.RemoveTags(stubborn); } catch (InvalidOperationException) { deleteFailed = true; }
            check("uninstall: one tag failing is reported, but the other is still removed",
                deleteFailed && stubborn.FindScript("OrangeFilterConfig") == null && stubborn.FindScript("OrangeFilter") != null);

            // ---- a failing platform is thrown, partial work is retried safely ----
            var flaky = new FlakyScripts();
            bool failed = false;
            try { publisher.Publish(flaky, Settings(), "1.4.0", url, createIfMissing: true); } catch (InvalidOperationException) { failed = true; }
            check("failure: the platform error reaches the caller", failed && flaky.Tags.Count == 1 && flaky.Tags[0].name == "OrangeFilterConfig");
            flaky.FailAdds = false;
            var retry = publisher.Publish(flaky, Settings(), "1.4.0", url, createIfMissing: true);
            check("failure: a retry completes without duplicating the first tag", retry.Config == TagAction.Unchanged && retry.Main == TagAction.Created && flaky.Tags.Count == 2);
        }

        /// <summary>Creates the first tag, then fails the second add.</summary>
        private class FlakyScripts : IScriptApi
        {
            public readonly List<Data> Tags = new List<Data>();
            public bool FailAdds = true;
            private int adds;

            public Data FindScript(string name) { return ScriptLookup.FindByName(Tags, name); }

            public ScriptReturn AddScript(Script s)
            {
                if (FailAdds && adds >= 1) throw new InvalidOperationException("503");
                adds++;
                var d = new Data { name = s.name, uuid = "f" + adds, html = s.html, src = s.src };
                Tags.Add(d);
                return new ScriptReturn { data = d };
            }

            public ScriptReturn UpdateScript(string uuid, Script s) { throw new NotSupportedException(); }

            public void DeleteScriptByUuid(string uuid) { throw new NotSupportedException(); }
        }
    }
}
