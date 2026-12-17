using System;
using System.Collections.Generic;
using System.Linq;
using BigCommerceAPI;
using BigCommerceAPI.Data.Script;
using FurnitureCommon.Filters;
using Newtonsoft.Json;

namespace FurnitureService.Filter
{
    public enum TagAction
    {
        /// <summary>The tag already had the wanted content.</summary>
        Unchanged,
        Created,
        Updated,
        /// <summary>The tag does not exist and creating it was not allowed.</summary>
        SkippedMissing,
        /// <summary>The tag existed and is not wanted any more (the consent tag of a store that left full mode).</summary>
        Removed
    }

    public class ConfigPublishResult
    {
        public TagAction Config { get; set; }
        public TagAction Main { get; set; }
        /// <summary>The consent tag <see cref="FilterConfigPublisher.ConsentTagName"/>: wanted only in full mode.</summary>
        public TagAction Consent { get; set; }
    }

    /// <summary>
    /// Publishes the filter settings and the address of the data files to the store page through two Script Manager tags:
    /// <c>OrangeFilterConfig</c> (inline, head) sets <c>window.OrangeFiltersConfig</c>, <c>OrangeFilter</c> (footer)
    /// loads the script. The config reaches the page before the script and without any extra request.
    /// </summary>
    public class FilterConfigPublisher
    {
        public const string ConfigTagName = "OrangeFilterConfig";
        public const string MainTagName = "OrangeFilter";

        /// <summary>
        /// Analytics consent (design decision 2): a tag in Script Manager's analytics category that only sets a flag. BigCommerce does not
        /// load it for a shopper who refused analytics in the store's consent banner, so the client adds visitor and session IDs only
        /// when the flag is there. Published only in full mode.
        /// </summary>
        public const string ConsentTagName = "OrangeFilterAnalytics";
        public const string ConsentTagHtml = "<script>window.OrangeFiltersAnalyticsConsent=true</script>";

        /// <summary>
        /// Where the generator publishes the files the client reads (FeedLayout.Folder under the store's filter folder). Relative, so it is the
        /// store's own address whatever its domain.
        /// </summary>
        public const string DefaultFeedsUrl = "/content/OrangeFilters/feeds";

        /// <summary>
        /// The configuration the storefront script reads: no token, no API address, only the settings and where the data files are.
        /// Nothing else is written, whatever else the settings hold (an old token in them never reaches the page). <c>hiddenFacets</c> are the facets the merchant unticked:
        /// the live client hides a facet only when the list names it and it is unticked, and shows every other facet
        /// (including ones that appeared after the merchant last saved). So an empty list, which is also what a store
        /// without a facet list gets, means "hide nothing". <c>ranges</c> are only the ticked ones. <c>synonyms</c> are the merchant's
        /// search synonym groups (an array of arrays of lower-case words, empty without any); clients before 1.6.0 ignore them.
        /// <c>searchSuggestions</c> is written as <c>true</c> only when the store has the suggestions under its search box switched on, and is absent otherwise.
        /// <c>analytics</c> (<c>mode</c>, <c>key</c>, <c>endpoint</c>, <c>sample</c> when set) is there only when the store's mode is counts or full, it
        /// has a key and the server settings give an https <paramref name="analyticsEndpoint"/>; otherwise it is absent and the page collects nothing.
        /// </summary>
        public static string BuildConfigJson(FilterSettings settings, string version, string feedsUrl = null, string analyticsEndpoint = null)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));

            var config = new ConfigDto
            {
                On = settings.On,
                HiddenFacets = Unticked(settings.FiltersViewModels),
                Ranges = Ticked(settings.RangesViewModels),
                Sorting = settings.SortingValue,
                Synonyms = Synonyms(settings.SearchSynonyms),
                SearchSuggestions = settings.SearchSuggestions ? true : (bool?)null,
                FeedsUrl = string.IsNullOrWhiteSpace(feedsUrl) ? DefaultFeedsUrl : feedsUrl.Trim(),
                Version = version,
                Analytics = Analytics(settings, analyticsEndpoint),
            };

            // The JSON goes inside <script>: nothing in it may close the tag or break a JavaScript string.
            return JsonConvert.SerializeObject(config, Formatting.None)
                .Replace("<", "\\u003c").Replace(">", "\\u003e").Replace("&", "\\u0026")
                .Replace("\u2028", "\\u2028").Replace("\u2029", "\\u2029");
        }

        /// <summary>Marks where the config JSON ends and <see cref="LoadingSnippet"/> begins inside the config tag.</summary>
        public const string LoadingMarker = ";/*of-loading*/";

        /// <summary>
        /// Hides the theme's own facets behind "Loading filters…" until the client has drawn its own (the client removes
        /// the <c>of-loading</c> class); pure CSS brings them back after 6 s if the script never arrives. Not on pages
        /// with a file extension (cart, account, ...) except the search page, and not when the filters are off.
        /// </summary>
        public const string LoadingSnippet = LoadingMarker
            + "(function(){var d=document,p=location.pathname;"
            + "if(window.OrangeFiltersConfig.On!==true||(/\\.[a-z]+$/i.test(p)&&p!=='/search.php')||location.search.indexOf('ignore=true')>=0)return;"
            + "var s=d.createElement('style');s.id='orange-filters-loading';"
            + "s.textContent='html.of-loading aside.page-sidebar>*{visibility:hidden;animation:of-reveal 0s 6s forwards}"
            + "html.of-loading aside.page-sidebar::before{content:\"Loading filters\\\\2026\";display:block;padding:12px 0;color:#767676;animation:of-gone 0s 6s forwards}"
            + "@keyframes of-reveal{to{visibility:visible}}@keyframes of-gone{to{opacity:0;height:0;padding:0;overflow:hidden}}';"
            + "d.head.appendChild(s);d.documentElement.classList.add('of-loading')})()";

        public static string BuildConfigHtml(FilterSettings settings, string version, string feedsUrl = null, string analyticsEndpoint = null)
        {
            return "<script>window.OrangeFiltersConfig=" + BuildConfigJson(settings, version, feedsUrl, analyticsEndpoint) + LoadingSnippet + ";</script>";
        }

        /// <summary>Whether the page of this store collects analytics at all with this server's endpoint.</summary>
        public static bool CollectsAnalytics(FilterSettings settings, string analyticsEndpoint)
        {
            return settings != null && settings.CurrentAnalyticsMode() != AnalyticsModes.Off
                && !string.IsNullOrWhiteSpace(settings.AnalyticsKey) && IsHttps(analyticsEndpoint);
        }

        /// <summary>Address of the versioned script file served by the app host.</summary>
        public static string ScriptUrl(string baseUrl, string version)
        {
            if (string.IsNullOrWhiteSpace(baseUrl)) throw new ArgumentException("Script base URL is required.", nameof(baseUrl));
            if (string.IsNullOrWhiteSpace(version)) throw new ArgumentException("Script version is required.", nameof(version));
            return baseUrl.Trim().TrimEnd('/') + "/orange-filters-" + version.Trim() + ".js";
        }

        /// <summary>
        /// Brings both tags to the wanted content, config first (it must exist when the script runs). Only changed
        /// tags are written. With <paramref name="createIfMissing"/> false a missing tag is left missing: a store still
        /// on the old script has a tag the app cannot see, and creating a second one would load two clients.
        /// The consent tag follows the analytics mode: there in full mode, removed in any other.
        /// Platform errors are thrown; the caller decides what a failed publish means.
        /// </summary>
        public ConfigPublishResult Publish(IScriptApi api, FilterSettings settings, string version, string scriptUrl, bool createIfMissing,
            string feedsUrl = null, string analyticsEndpoint = null)
        {
            var html = BuildConfigHtml(settings, version, feedsUrl, analyticsEndpoint);
            var result = new ConfigPublishResult();

            result.Config = Ensure(api, new Script
            {
                name = ConfigTagName,
                description = ConfigTagName,
                kind = "script_tag",
                html = html,
                location = "head",
                visibility = "storefront",
                load_method = "default",
                consent_category = "essential",
                auto_uninstall = true,
            }, existing => existing.html != null && existing.html.Trim() == html, createIfMissing);

            result.Main = Ensure(api, new Script
            {
                name = MainTagName,
                description = MainTagName,
                kind = "src",
                src = scriptUrl,
                location = "footer",
                visibility = "storefront",
                load_method = "default",
                consent_category = "essential",
                auto_uninstall = true,
            }, existing => string.Equals(existing.src, scriptUrl, StringComparison.Ordinal), createIfMissing);

            var wantConsent = CollectsAnalytics(settings, analyticsEndpoint) && settings.CurrentAnalyticsMode() == AnalyticsModes.Full;
            if (wantConsent)
            {
                result.Consent = Ensure(api, new Script
                {
                    name = ConsentTagName,
                    description = ConsentTagName,
                    kind = "script_tag",
                    html = ConsentTagHtml,
                    location = "head",
                    visibility = "storefront",
                    load_method = "default",
                    consent_category = "analytics",
                    auto_uninstall = true,
                }, existing => existing.html != null && existing.html.Trim() == ConsentTagHtml,
                    // our client is on the page (its config tag is there): the mode switch may add the flag tag on a plain save
                    createIfMissing || result.Config != TagAction.SkippedMissing);
            }
            else
            {
                var existing = api.FindScript(ConsentTagName);
                if (existing != null)
                {
                    api.DeleteScriptByUuid(existing.uuid);
                    result.Consent = TagAction.Removed;
                }
            }

            return result;
        }

        /// <summary>
        /// Removes the tags the app owns (exact names, so a tag of another client with a similar name is never
        /// touched). Returns the names removed. A tag that is already gone is not an error; a platform error is thrown
        /// after the other tag was still tried, so one failure does not leave the second tag behind.
        /// </summary>
        public static List<string> RemoveTags(IScriptApi api)
        {
            var removed = new List<string>();
            Exception first = null;
            foreach (var name in new[] { MainTagName, ConfigTagName, ConsentTagName })
            {
                try
                {
                    var tag = api.FindScript(name);
                    if (tag == null) continue;
                    api.DeleteScriptByUuid(tag.uuid);
                    removed.Add(name);
                }
                catch (Exception e)
                {
                    if (first == null) first = e;
                }
            }

            if (first != null) throw first;
            return removed;
        }

        private static TagAction Ensure(IScriptApi api, Script wanted, Func<BigCommerceAPI.Data.Script.Data, bool> isCurrent, bool createIfMissing)
        {
            var existing = api.FindScript(wanted.name);
            if (existing == null)
            {
                if (!createIfMissing) return TagAction.SkippedMissing;
                api.AddScript(wanted);
                return TagAction.Created;
            }

            if (isCurrent(existing)) return TagAction.Unchanged;

            // Only the content changes; the placement the tag was created with stays.
            api.UpdateScript(existing.uuid, new Script { name = wanted.name, html = wanted.html, src = wanted.src });
            return TagAction.Updated;
        }

        /// <summary>
        /// The merchant's synonym groups for the search page; an empty list without any. The form refuses a text over the limits, so the cut
        /// to <see cref="SearchSynonymParser.MaxGroups"/> only guards the tag size against a settings file edited by hand.
        /// </summary>
        private static List<List<string>> Synonyms(string text)
        {
            return SearchSynonymParser.Parse(text).Take(SearchSynonymParser.MaxGroups).ToList();
        }

        private static AnalyticsDto Analytics(FilterSettings settings, string endpoint)
        {
            if (!CollectsAnalytics(settings, endpoint)) return null;
            var sample = settings.AnalyticsSample;
            return new AnalyticsDto
            {
                Mode = settings.CurrentAnalyticsMode(),
                Key = settings.AnalyticsKey.Trim(),
                Endpoint = endpoint.Trim(),
                Sample = sample.HasValue && sample.Value >= 0 && sample.Value < 1 ? sample : null,
            };
        }

        private static bool IsHttps(string url)
        {
            Uri uri;
            return !string.IsNullOrWhiteSpace(url) && Uri.TryCreate(url.Trim(), UriKind.Absolute, out uri) && uri.Scheme == Uri.UriSchemeHttps;
        }

        private static List<string> Ticked(IEnumerable<CheckBoxViewModel> items)
        {
            return (items ?? Enumerable.Empty<CheckBoxViewModel>())
                .Where(i => i != null && i.IsChecked && !string.IsNullOrWhiteSpace(i.Text))
                .Select(i => i.Text.Trim())
                .ToList();
        }

        private static List<string> Unticked(IEnumerable<CheckBoxViewModel> items)
        {
            return (items ?? Enumerable.Empty<CheckBoxViewModel>())
                .Where(i => i != null && !i.IsChecked && !string.IsNullOrWhiteSpace(i.Text))
                .Select(i => i.Text.Trim())
                .ToList();
        }

        private class ConfigDto
        {
            [JsonProperty("On")] public bool On { get; set; }
            [JsonProperty("hiddenFacets")] public List<string> HiddenFacets { get; set; }
            [JsonProperty("ranges")] public List<string> Ranges { get; set; }
            [JsonProperty("sorting")] public string Sorting { get; set; }
            [JsonProperty("synonyms")] public List<List<string>> Synonyms { get; set; }
            // only when on: a config without the field is the same as false (clients before 1.9.0 ignore it)
            [JsonProperty("searchSuggestions", NullValueHandling = NullValueHandling.Ignore)] public bool? SearchSuggestions { get; set; }
            [JsonProperty("feedsUrl")] public string FeedsUrl { get; set; }
            [JsonProperty("version")] public string Version { get; set; }
            // only when the page collects: clients before 1.9.0 ignore it
            [JsonProperty("analytics", NullValueHandling = NullValueHandling.Ignore)] public AnalyticsDto Analytics { get; set; }
        }

        private class AnalyticsDto
        {
            [JsonProperty("mode")] public string Mode { get; set; }
            [JsonProperty("key")] public string Key { get; set; }
            [JsonProperty("endpoint")] public string Endpoint { get; set; }
            // only below 1: the client reads a missing sample as "every page view"
            [JsonProperty("sample", NullValueHandling = NullValueHandling.Ignore)] public double? Sample { get; set; }
        }
    }
}
