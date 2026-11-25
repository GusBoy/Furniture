using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using BigCommerceAPI;
using FurnitureCommon;
using FurnitureFeed;
using FurnitureService.Filter;

namespace FurnitureService.Checks
{
    /// <summary>
    /// Opt-in, writes to a real store: set FILTER_CHECK_XML (a BigcommerceSettiing*.xml), FILTER_PUBLISH_STORE (a StoreId from it) and
    /// FILTER_PUBLISH=yes. Runs FeedJob for that store exactly as the service would (REST read, WebDAV write, LegacyFiles on unless
    /// FILTER_PUBLISH_LEGACY=no), except that nothing is
    /// saved to the database and LastSync is treated as set, so the merchant's settings.json is not rewritten. Prints the report; secrets never.
    /// </summary>
    internal static class LivePublish
    {
        /// <summary>
        /// Opt-in dry run: FILTER_CHECK_XML, FILTER_PUBLISH_STORE and FILTER_DRYRUN_OUT (a local folder). Reads the store's catalog over REST (GET only)
        /// and builds the files into that folder (feeds/index.json and the build folder) instead of the store's WebDAV. Nothing is written to the
        /// store or the database. Store switches are the defaults, as on orange5 in production (Category facet on, subcategory products merged).
        /// </summary>
        public static void DryRun(Action<string, bool> check)
        {
            var xmlPath = Environment.GetEnvironmentVariable("FILTER_CHECK_XML");
            var storeId = Environment.GetEnvironmentVariable("FILTER_PUBLISH_STORE");
            var output = Environment.GetEnvironmentVariable("FILTER_DRYRUN_OUT");
            if (string.IsNullOrEmpty(xmlPath) || string.IsNullOrEmpty(storeId) || string.IsNullOrEmpty(output)) return;

            var e = XDocument.Load(xmlPath).Descendants("BigcommerceSetting").FirstOrDefault(x => (string)x.Element("StoreId") == storeId);
            if (e == null) { check("dry run: store found in xml", false); return; }
            Func<string, string> f = n => (string)e.Element(n);
            var setting = new BigcommerceSetting { SettingsId = Guid.NewGuid(), StoreId = storeId, Name = f("Name"), LegacyFiles = false, LastSync = DateTime.Now };
            var api = new BcApi(f("ClientId"), storeId, f("AccessToken"), 0);
            Console.WriteLine("dry run: store " + storeId + " -> " + output);
            var target = new FeedTarget { Source = new RestCatalogSource(api, 3, 3000, m => Console.WriteLine("  " + m)), Store = new LocalFeedStore(output) };
            var report = FeedJob.Run(setting, target, null, m => Console.WriteLine("  " + m));
            Console.WriteLine("dry run: " + (report.Ok ? "ok" : "NOT ok " + report.Error) + ", " + report.CategoryFiles + " category files, " + report.Products + " products");
            check("dry run: the run built everything", report.Ok);
        }

        public static void Run(Action<string, bool> check)
        {
            var xmlPath = Environment.GetEnvironmentVariable("FILTER_CHECK_XML");
            var storeId = Environment.GetEnvironmentVariable("FILTER_PUBLISH_STORE");
            if (string.IsNullOrEmpty(xmlPath) || string.IsNullOrEmpty(storeId) || Environment.GetEnvironmentVariable("FILTER_PUBLISH") != "yes") return;

            var e = XDocument.Load(xmlPath).Descendants("BigcommerceSetting").FirstOrDefault(x => (string)x.Element("StoreId") == storeId);
            if (e == null) { check("publish: store found in xml", false); return; }
            Func<string, string> f = n => (string)e.Element(n);

            var setting = new BigcommerceSetting
            {
                SettingsId = Guid.NewGuid(), StoreId = storeId, Name = f("Name"), ClientId = f("ClientId"), AccessToken = f("AccessToken"),
                WebDavPath = f("WebDavPath"), WebDavUser = f("WebDavUser"), WebDavToken = f("WebDavToken"),
                // FILTER_PUBLISH_LEGACY=no: only the new files (feeds/), the old client's files on the store stay as they are
                LegacyFiles = Environment.GetEnvironmentVariable("FILTER_PUBLISH_LEGACY") != "no", LastSync = DateTime.Now,
            };
            var folder = setting.WebDavPath.TrimEnd('/') + "/" + (Environment.GetEnvironmentVariable("FILTER_PUBLISH_FOLDER") ?? "content/OrangeFilters").Trim('/') + "/";
            Console.WriteLine("publish: store " + storeId + ", WebDAV host " + new Uri(folder).Host + ", folder " + new Uri(folder).AbsolutePath);

            var api = new BcApi(setting.ClientId, setting.StoreId, setting.AccessToken, 0);
            var target = new FeedTarget
            {
                Source = new RestCatalogSource(api, 3, 3000, m => Console.WriteLine("  " + m)),
                Store = new WebDavFeedStore(folder, setting.WebDavUser, setting.WebDavToken),
            };
            var report = FeedJob.Run(setting, target, null, m => Console.WriteLine("  " + m));
            Console.WriteLine(report.ToJson());
            var output = Environment.GetEnvironmentVariable("FILTER_PUBLISH_REPORT");
            if (!string.IsNullOrEmpty(output)) File.WriteAllText(output, report.ToJson());
            check("publish: the run published everything", report.Ok);
        }
    }
}
