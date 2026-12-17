using System;
using System.IO;
using System.Linq;
using FurnitureCommon.Filters;
using FurnitureFeed;
using FurnitureService.Filter;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace FurnitureService.Checks
{
    /// <summary>
    /// The merchant's rules (redirects, pins, facet options, texts: design arch-epic-freshclick-parity, AD-20..AD-26): the file the storefront
    /// reads next to the catalog files (feeds/rules.json), its version in the config tag, and old settings files without rules.
    /// </summary>
    internal static class MerchantRulesChecks
    {
        private const string Rules = "{\"search\":{\"redirects\":[{\"terms\":[\"returns\"],\"url\":\"/returns/\"}]},\"texts\":{\"Show More\":\"Показать ещё\"}}";

        private static FilterSettings WithRules(string json)
        {
            var settings = FilterSettings.ForNewStore("abc");
            settings.Rules = json == null ? null : JObject.Parse(json);
            return settings;
        }

        public static void Run(Action<string, bool> check)
        {
            var built = MerchantRulesFile.Build(WithRules(Rules));
            check("rules: the file is the merchant's object, compact, with format 1", built != null
                && JObject.Parse(built.Json).Value<int>("format") == 1
                && JObject.Parse(built.Json)["search"]["redirects"][0].Value<string>("url") == "/returns/"
                && !built.Json.Contains("\n") && !built.Json.Contains("  "));
            check("rules: the version is 12 lower-case hex characters", built != null && built.Version.Length == 12 && built.Version.All(c => "0123456789abcdef".IndexOf(c) >= 0));
            check("rules: the same rules give the same version, other rules another",
                MerchantRulesFile.Build(WithRules(Rules)).Version == built.Version
                && MerchantRulesFile.Build(WithRules("{\"texts\":{\"Show More\":\"More\"}}")).Version != built.Version);
            check("rules: a format the merchant wrote is replaced by the one the client reads",
                JObject.Parse(MerchantRulesFile.Build(WithRules("{\"format\":7,\"grid\":{\"perPage\":24}}")).Json).Value<int>("format") == 1);
            check("rules: no rules, or an empty object, is no file", MerchantRulesFile.Build(WithRules(null)) == null && MerchantRulesFile.Build(WithRules("{}")) == null);
            var huge = "{\"texts\":{" + string.Join(",", Enumerable.Range(0, 20000).Select(i => "\"k" + i + "\":\"" + new string('x', 40) + "\"")) + "}}";
            check("rules: rules over the size limit are no file (the client would refuse them anyway)", MerchantRulesFile.Build(WithRules(huge)) == null);
            check("rules: the settings object is not changed by building", WithRules(Rules).Rules["format"] == null);

            // old settings files have no Rules: they read as null and the tag has no rulesVersion
            var legacy = JsonConvert.DeserializeObject<FilterSettings>("{\"On\":true,\"SortingValue\":\"\"}");
            check("rules: a settings file written before the field reads with no rules", legacy.Rules == null);
            var plainTag = JObject.Parse(FilterConfigPublisher.BuildConfigJson(legacy, "1.12.0"));
            check("rules: without rules the config tag has no rulesVersion", plainTag["rulesVersion"] == null);
            check("rules: rules in the settings alone do not reach the tag: only a version of a written file does",
                JObject.Parse(FilterConfigPublisher.BuildConfigJson(WithRules(Rules), "1.12.0"))["rulesVersion"] == null);
            var ruledTag = JObject.Parse(FilterConfigPublisher.BuildConfigJson(WithRules(Rules), "1.12.0", null, built.Version));
            check("rules: the version of the written file goes into the config tag", ruledTag.Value<string>("rulesVersion") == built.Version);
            check("rules: a version that is not 12 hex characters is left out of the tag",
                JObject.Parse(FilterConfigPublisher.BuildConfigJson(legacy, "1.12.0", null, "ABC</script>"))["rulesVersion"] == null);
            var roundTrip = JsonConvert.DeserializeObject<FilterSettings>(JsonConvert.SerializeObject(WithRules(Rules)));
            check("rules: the rules survive a save of the settings file", MerchantRulesFile.Build(roundTrip).Version == built.Version);

            // the file next to the catalog files
            var root = Path.Combine(Path.GetTempPath(), "of-rules-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new LocalFeedStore(root);
                var version = MerchantRulesFile.Write(store.Write, WithRules(Rules));
                var written = store.Read(FeedLayout.Folder + "/" + MerchantRulesFile.FileName);
                check("rules: the file goes next to the catalog files", MerchantRulesFile.Path == FeedLayout.Folder + "/" + MerchantRulesFile.FileName);
                check("rules: Write puts the file in feeds/ and returns its version", version == built.Version && written == built.Json);
                var empty = new LocalFeedStore(root + "-empty");
                check("rules: Write with no rules writes nothing and returns null",
                    MerchantRulesFile.Write(empty.Write, WithRules(null)) == null && empty.Read(FeedLayout.Folder + "/" + MerchantRulesFile.FileName) == null);
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
                try { Directory.Delete(root + "-empty", true); } catch { }
            }
        }
    }
}
