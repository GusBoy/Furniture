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

        // The merchant's rules (redirects, pins, hides, facet options, texts ...: design arch-epic-freshclick-parity, AD-20). Too big for the config
        // tag, so they are published as feeds/rules.json (MerchantRulesFile) and the tag carries only their version. Kept as the JSON object the
        // storefront reads; the storefront checks every field itself. Files written before the field existed deserialize with null: no rules.
        public Newtonsoft.Json.Linq.JObject Rules { get; set; }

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
}
