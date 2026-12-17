using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using FurnitureCommon.Filters;

namespace FurnitureService.Checks
{
    internal static class Program
    {
        private static int failed;

        private static void Check(string name, bool ok)
        {
            Console.WriteLine((ok ? "PASS " : "FAIL ") + name);
            if (!ok) failed++;
        }

        private static int Main()
        {
            SettingsChecks.Run(Check);
            TokenChecks.Run(Check);
            ScriptChecks.Run(Check);
            DatabaseChecks.Run(Check);
            InstallNotifierChecks.Run(Check);
            SynonymChecks.Run(Check);
            ConfigPublisherChecks.Run(Check);
            AnalyticsSettingsChecks.Run(Check);
            AdminTrackerChecks.Run(Check);
            MockStoreChecks.Run(Check);
            FeedMapperChecks.Run(Check);
            RestCatalogChecks.Run(Check);
            OrangeRestChecks.Run(Check);
            FeedPublisherChecks.Run(Check);
            SuggestFileChecks.Run(Check);
            FeedJobChecks.Run(Check);
            LiveChecks.Run(Check);
            LivePublish.Run(Check);
            LivePublish.DryRun(Check);
            ClientPublish.Run(Check);
            ConfigPublish.Run(Check);
            Console.WriteLine(failed == 0 ? "ALL PASSED" : failed + " FAILED");
            return failed == 0 ? 0 : 1;
        }
    }

    internal static class SettingsChecks
    {
        // settings.json exactly as published on orange5 before the token fields existed.
        private const string LegacyJson =
            "{\"FiltersViewModels\":[{\"Id\":0,\"Text\":\"Category\",\"IsChecked\":true},{\"Id\":0,\"Text\":\"Size\",\"IsChecked\":false}]," +
            "\"SortingValue\":\"featured\",\"StoreId\":null,\"On\":true," +
            "\"RangesViewModels\":[{\"Id\":1,\"Text\":\"Price\",\"IsChecked\":true}]," +
            "\"RatingList\":[{\"Disabled\":false,\"Group\":null,\"Selected\":false,\"Text\":\"Featured Items\",\"Value\":\"featured\"}]}";

        public static void Run(Action<string, bool> check)
        {
            var legacy = JsonConvert.DeserializeObject<FilterSettings>(LegacyJson);
            check("legacy file loads without token fields", legacy != null && legacy.StorefrontToken == null && legacy.TokenExpires == null && legacy.ChannelId == null);
            check("legacy file keeps merchant settings", legacy.On && legacy.SortingValue == "featured" && legacy.FiltersViewModels.Count == 2 && legacy.RangesViewModels.Count == 1);

            legacy.StorefrontToken = "tok";
            legacy.TokenExpires = 1790000000L;
            legacy.ChannelId = 1;
            var withToken = JsonConvert.DeserializeObject<FilterSettings>(JsonConvert.SerializeObject(legacy));
            check("token fields round-trip", withToken.StorefrontToken == "tok" && withToken.TokenExpires == 1790000000L && withToken.ChannelId == 1);
            check("merchant settings identical after round-trip",
                withToken.On && withToken.SortingValue == "featured"
                && withToken.FiltersViewModels[1].Text == "Size" && !withToken.FiltersViewModels[1].IsChecked
                && withToken.RangesViewModels[0].Text == "Price");

            // What a merchant save does in FilterAppWeb.GenerateSettings: load whole file, change On/checkboxes, write back.
            withToken.On = false;
            withToken.FiltersViewModels[0].IsChecked = false;
            var afterSave = JsonConvert.DeserializeObject<FilterSettings>(JsonConvert.SerializeObject(withToken));
            check("merchant save keeps token and expiry", afterSave.StorefrontToken == "tok" && afterSave.TokenExpires == 1790000000L && afterSave.ChannelId == 1);

            // Old consumers must ignore the new keys (Newtonsoft default MissingMemberHandling.Ignore).
            var oldShape = JsonConvert.DeserializeAnonymousType(JsonConvert.SerializeObject(withToken), new { On = false, SortingValue = "" });
            check("consumer without token fields reads file fine", oldShape.SortingValue == "featured");
        }
    }
}
