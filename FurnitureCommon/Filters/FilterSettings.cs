using System.Collections.Generic;
#if NETFRAMEWORK
using System.Web.Mvc;
#else
using Microsoft.AspNetCore.Mvc.Rendering;
#endif

namespace FurnitureCommon.Filters
{
    public class FilterSettings
    {
        public IList<CheckBoxViewModel> FiltersViewModels { get; set; }
        private IList<CheckBoxViewModel> rangesViewModels { get; set; }
        private IList<SelectListItem> ratingList { get; set; }
        public string SortingValue { get; set; }
        public string StoreId { get; set; }
        public bool On { get; set; } = false;

        // Storefront GraphQL token (read-only, CORS-restricted). Optional: files written
        // before these fields existed deserialize with nulls, and old clients ignore them.
        public string StorefrontToken { get; set; }
        // Unix time (seconds) when StorefrontToken expires.
        public long? TokenExpires { get; set; }
        public int? ChannelId { get; set; }

        // The "Search synonyms" field as the merchant typed it: one group per line, words separated by commas
        // (SearchSynonymParser). Files written before the field existed deserialize with null: no synonyms.
        public string SearchSynonyms { get; set; }

        // Suggestions under the theme's search box (storefront-search-suggestions): switched on store by store, in the settings file by hand
        // like the store's other switches. Files written before the field existed deserialize with false; the config tag carries it only when true.
        public bool SearchSuggestions { get; set; }

        // Filter analytics (openspec/changes/filter-analytics, decision 2): "off", "counts" or "full". Files written before the field
        // existed deserialize with null, which reads as off (CurrentAnalyticsMode); a new install gets counts (ForNewStore).
        public string AnalyticsMode { get; set; }

        // The store's ingest key: 22 random URL-safe characters, written to the page, not a secret (it only names the store to the ingest).
        public string AnalyticsKey { get; set; }

        // Share of page views that send events, 0..1; null means all of them.
        public double? AnalyticsSample { get; set; }

        /// <summary>The analytics mode as the app uses it: "counts" or "full" when set so, "off" for anything else (null, empty, unknown).</summary>
        public string CurrentAnalyticsMode()
        {
            var mode = (AnalyticsMode ?? "").Trim().ToLowerInvariant();
            return mode == AnalyticsModes.Counts || mode == AnalyticsModes.Full ? mode : AnalyticsModes.Off;
        }

        /// <summary>
        /// The mode chosen in the settings form. Returns true when the mode changed. A missing or unknown value keeps the mode, so a form
        /// without the switch cannot turn the analytics off. A store that starts collecting without a key (a file from before the
        /// analytics) gets one; switching off keeps the key, so a later switch back keeps the store's history under the same key.
        /// </summary>
        public bool ApplyAnalyticsMode(string requested)
        {
            var mode = (requested ?? "").Trim().ToLowerInvariant();
            if (mode != AnalyticsModes.Off && mode != AnalyticsModes.Counts && mode != AnalyticsModes.Full) return false;
            if (mode != AnalyticsModes.Off && string.IsNullOrWhiteSpace(AnalyticsKey)) AnalyticsKey = NewAnalyticsKey();
            if (mode == CurrentAnalyticsMode()) return false;
            AnalyticsMode = mode;
            return true;
        }

        /// <summary>A new ingest key: 16 random bytes, base64url without padding (22 characters).</summary>
        public static string NewAnalyticsKey()
        {
            var bytes = new byte[16];
            using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }

            return System.Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        public IList<CheckBoxViewModel> RangesViewModels
        {
            get
            {
                if(rangesViewModels == null)
                {
                    rangesViewModels = new List<CheckBoxViewModel>();
                }

                return rangesViewModels;
            }
            set
            {
                rangesViewModels = value;
            }
        }

        public IList<SelectListItem> RatingList
        {
            get
            {
                if (ratingList == null)
                {
                    ratingList = new List<SelectListItem>();
                }

                return ratingList;
            }
            set
            {
                ratingList = value;
            }
        }

        public FilterSettings()
        {          
        }

        /// <summary>
        /// Settings of a store that has just installed the app, without the generator: default ranges and sorting
        /// choices, filters off until the merchant saves, and an empty (not missing) facet list. The form lists
        /// facets only once there is a list, and the storefront shows every facet while nothing is unticked.
        /// </summary>
        public static FilterSettings ForNewStore(string storeId)
        {
            var settings = new FilterSettings
            {
                StoreId = storeId,
                SortingValue = "featured",
                FiltersViewModels = new List<CheckBoxViewModel>(),
                AnalyticsMode = AnalyticsModes.Counts,
                AnalyticsKey = NewAnalyticsKey(),
            };
            settings.Init();
            return settings;
        }

        public void Init()
        {
            RangesViewModels = GetRanges();
            RatingList = GetRating();
        }

        private IList<CheckBoxViewModel> GetRanges()
        {
          
            return new List<CheckBoxViewModel>
            {
                new CheckBoxViewModel { Id = 1, Text = "Price", IsChecked = true },
                new CheckBoxViewModel { Id = 2, Text = "Width", IsChecked = true },
                new CheckBoxViewModel { Id = 2, Text = "Height", IsChecked = true },
                new CheckBoxViewModel { Id = 2, Text = "Depth ", IsChecked = true },
                new CheckBoxViewModel { Id = 2, Text = "Weight ", IsChecked = true },
            };
        }

        private IList<SelectListItem> GetRating()
        {         

            return new List<SelectListItem>
            {
                new SelectListItem { Text = "Featured Items", Value = "featured" },
                new SelectListItem { Text = "Best Selling", Value = "bestselling" },
                new SelectListItem { Text = "A to Z", Value = "alphaasc" },
                new SelectListItem { Text = "Z to A", Value = "alphadesc" },
                new SelectListItem { Text = "Price: Ascending", Value = "priceasc" },
                new SelectListItem { Text = "Price: Descending", Value = "pricedesc" }
            };
        }
    }

    /// <summary>The analytics modes of a store (design decision 2).</summary>
    public static class AnalyticsModes
    {
        public const string Off = "off";
        public const string Counts = "counts";
        public const string Full = "full";
    }
}
