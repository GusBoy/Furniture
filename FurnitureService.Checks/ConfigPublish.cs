using System;
using System.Linq;
using System.Xml.Linq;
using BigCommerceAPI;
using BigCommerceAPI.Data.Script;
using FurnitureService.Filter;
using Newtonsoft.Json.Linq;

namespace FurnitureService.Checks
{
    /// <summary>
    /// Opt-in, writes to a real store: adds "loadMore":true to the live OrangeFilterConfig script tag, touching only its html field (name
    /// unchanged, every other field of the tag - location, kind, visibility, ... - left as it is on the store, per FilterConfigPublisher.Ensure's
    /// own convention). The publisher itself does not know about loadMore yet (design, decision 6), so this edits the tag's JSON directly rather
    /// than going through Publish. Needs FILTER_CHECK_XML, FILTER_PUBLISH_STORE and FILTER_PUBLISH_CONFIG=yes. Prints the tag's current JSON
    /// before and after (merchant filter settings only - no token, no credentials - so safe to print) so a manual rollback is always possible
    /// by hand; nothing else is ever secret here, but WebDAV/API credentials themselves are still never printed.
    /// </summary>
    internal static class ConfigPublish
    {
        private const string Prefix = "<script>window.OrangeFiltersConfig=";

        public static void Run(Action<string, bool> check)
        {
            var xmlPath = Environment.GetEnvironmentVariable("FILTER_CHECK_XML");
            var storeId = Environment.GetEnvironmentVariable("FILTER_PUBLISH_STORE");
            if (string.IsNullOrEmpty(xmlPath) || string.IsNullOrEmpty(storeId) || Environment.GetEnvironmentVariable("FILTER_PUBLISH_CONFIG") != "yes") return;

            var e = XDocument.Load(xmlPath).Descendants("BigcommerceSetting").FirstOrDefault(x => (string)x.Element("StoreId") == storeId);
            if (e == null) { check("config publish: store found in xml", false); return; }
            Func<string, string> f = n => (string)e.Element(n);
            var api = new BcApi(f("ClientId"), storeId, f("AccessToken"), 0);
            Console.WriteLine("config publish: store " + storeId);

            var tag = api.FindScript(FilterConfigPublisher.ConfigTagName);
            if (tag == null) { check("config publish: live " + FilterConfigPublisher.ConfigTagName + " tag found", false); return; }

            var end = tag.html.IndexOf(FilterConfigPublisher.LoadingMarker, StringComparison.Ordinal);
            var tail = end < 0 ? null : tag.html.Substring(end);
            var wellFormed = tag.html.StartsWith(Prefix, StringComparison.Ordinal) && end > Prefix.Length;
            check("config publish: the live tag has the expected shape (config json + loading snippet)", wellFormed);
            if (!wellFormed) return;

            var before = JObject.Parse(tag.html.Substring(Prefix.Length, end - Prefix.Length));
            Console.WriteLine("  current config: " + before.ToString(Newtonsoft.Json.Formatting.None));

            if ((bool?)before["loadMore"] == true)
            {
                check("config publish: loadMore already true on the live tag - nothing to write", true);
                return;
            }

            var after = (JObject)before.DeepClone();
            after["loadMore"] = true;
            var newJson = after.ToString(Newtonsoft.Json.Formatting.None)
                .Replace("<", "\\u003c").Replace(">", "\\u003e").Replace("&", "\\u0026")
                .Replace("\u2028", "\\u2028").Replace("\u2029", "\\u2029");
            var newHtml = Prefix + newJson + tail;
            Console.WriteLine("  new config: " + newJson);

            api.UpdateScript(tag.uuid, new Script { name = tag.name, html = newHtml });

            var reread = api.FindScript(FilterConfigPublisher.ConfigTagName);
            var rereadEnd = reread == null ? -1 : reread.html.IndexOf(FilterConfigPublisher.LoadingMarker, StringComparison.Ordinal);
            var rereadJson = rereadEnd < 0 ? null : JObject.Parse(reread.html.Substring(Prefix.Length, rereadEnd - Prefix.Length));
            check("config publish: the live tag now reads loadMore:true", rereadJson != null && (bool?)rereadJson["loadMore"] == true);

            var beforeMinusLoadMore = (JObject)before.DeepClone(); beforeMinusLoadMore.Remove("loadMore");
            var afterMinusLoadMore = rereadJson == null ? null : (JObject)rereadJson.DeepClone();
            if (afterMinusLoadMore != null) afterMinusLoadMore.Remove("loadMore");
            check("config publish: every other field is unchanged", afterMinusLoadMore != null && JToken.DeepEquals(beforeMinusLoadMore, afterMinusLoadMore));
            check("config publish: only html changed on the tag (name still " + FilterConfigPublisher.ConfigTagName + ")", reread != null && reread.name == FilterConfigPublisher.ConfigTagName);
        }
    }
}
