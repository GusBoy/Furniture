using System;
using BigCommerceAPI.Data.Script;
using Newtonsoft.Json;

namespace FurnitureService.Checks
{
    internal static class ScriptChecks
    {
        public static void Run(Action<string, bool> check)
        {
            var list = new[]
            {
                new Data { name = "Jquery", uuid = "u-jq" },
                new Data { name = "OrangeFilterConfig", uuid = "u-cfg" },
                new Data { name = "OrangeFilter", uuid = "u-main" },
                null,
                new Data { name = null, uuid = "u-null" },
            };

            check("script lookup: exact name wins over a longer name listed first",
                ScriptLookup.FindByName(list, "OrangeFilter") != null && ScriptLookup.FindByName(list, "OrangeFilter").uuid == "u-main");
            check("script lookup: config tag found by its own name", ScriptLookup.FindByName(list, "OrangeFilterConfig").uuid == "u-cfg");
            check("script lookup: case-insensitive and trimmed", ScriptLookup.FindByName(list, "  orangefilter ").uuid == "u-main");
            check("script lookup: prefix does not match", ScriptLookup.FindByName(list, "Orange") == null);
            check("script lookup: missing name gives null", ScriptLookup.FindByName(list, "Nope") == null);
            check("script lookup: empty name and null list give null",
                ScriptLookup.FindByName(list, "") == null && ScriptLookup.FindByName(null, "x") == null);

            // Request body: html is sent for inline tags and omitted when not set (existing AddScript callers).
            var settings = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore, DefaultValueHandling = DefaultValueHandling.Ignore };
            var inline = JsonConvert.SerializeObject(new Script { name = "OrangeFilterConfig", kind = "script_tag", location = "head", html = "<script>1</script>" }, settings);
            var linked = JsonConvert.SerializeObject(new Script { name = "OrangeFilter", kind = "src", src = "https://x/f.js" }, settings);
            check("script request: html is serialized for an inline tag", inline.Contains("\"html\":\"<script>1</script>\""));
            check("script request: html omitted when null", !linked.Contains("html"));
        }
    }
}
