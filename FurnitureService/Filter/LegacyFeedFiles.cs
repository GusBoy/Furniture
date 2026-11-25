using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FurnitureCommon.Filters;
using FurnitureFeed;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace FurnitureService.Filter
{
    /// <summary>
    /// The files of the old client (filterOrangeAppCat5.js), written from the same data as the new ones, at the same places and in the same
    /// form: Category/&lt;address with underscores&gt;.json, AllProducts/ProductsViewAll.json, AllProducts/stats.json and, only for a store's first
    /// build, Category/settings.json. They are overwritten in place, as before. Only for stores still on the old client (LegacyFiles).
    /// </summary>
    public static class LegacyFeedFiles
    {
        public static int Write(IFeedStore store, IList<BuiltCategory> categories, IList<FeedProduct> allProducts, DateTime now, bool firstBuild)
        {
            var written = 0;
            foreach (var built in categories)
            {
                var address = built.Feed.CategoryUrl;
                if (string.IsNullOrEmpty(address)) continue;
                store.Write("Category/" + FeedLayout.LegacyCategoryFileName(address), JsonConvert.SerializeObject(built.Feed, OldShape));
                written++;
            }

            store.Write("AllProducts/ProductsViewAll.json", JsonConvert.SerializeObject(allProducts, OldShape));
            store.Write("AllProducts/stats.json", JsonConvert.SerializeObject(new FurnitureCommon.Stats { Updated = now }));
            written += 2;

            if (firstBuild)
            {
                store.Write("Category/settings.json", JsonConvert.SerializeObject(FirstSettings(categories)));
                written++;
            }
            return written;
        }

        /// <summary>The merchant's starting settings: every facet name met in any category, all ticked.</summary>
        public static FilterSettings FirstSettings(IEnumerable<BuiltCategory> categories)
        {
            var names = new List<string>();
            foreach (var built in categories)
            {
                foreach (var facet in built.Feed.CustomFilds)
                {
                    if (!names.Contains(facet.CustomFieldName)) names.Add(facet.CustomFieldName);
                }
            }
            var settings = new FilterSettings();
            settings.Init();
            settings.FiltersViewModels = names.Select(n => new CheckBoxViewModel { Text = n, IsChecked = true }).ToList();
            return settings;
        }

        /// <summary>The old client's files keep exactly their old members: the subcategory tree of the new client is left out.</summary>
        private static readonly JsonSerializerSettings OldShape = new JsonSerializerSettings { ContractResolver = new WithoutTreeMembers() };

        private sealed class WithoutTreeMembers : DefaultContractResolver
        {
            protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization memberSerialization)
            {
                var property = base.CreateProperty(member, memberSerialization);
                if ((member.DeclaringType == typeof(CategoryFeed) && member.Name == nameof(CategoryFeed.Subcategories))
                    || (member.DeclaringType == typeof(FeedProduct) && member.Name == nameof(FeedProduct.CategoryIds)))
                {
                    property.ShouldSerialize = _ => false;
                }
                return property;
            }
        }
    }
}
