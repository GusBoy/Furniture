using System;
using System.Collections.Generic;
using System.Linq;
using BigCommerceAPI;
using FurnitureCommon;
using FurnitureFeed;

namespace FurnitureService.Filter
{
    /// <summary>
    /// The production wiring of <see cref="FeedRunner"/>: the stores from the database, REST with each store's app token, the store's own
    /// WebDAV, and the result written back to the store's record (status, report, and the last successful build only after a full success).
    /// Replaces FilterBuilder.Start, which is no longer called.
    /// </summary>
    public static class FeedRun
    {
        /// <summary>The old Windows hosts: the store records in SQL Server.</summary>
        public static List<RunReport> Start(string storeId = "", string log = "filter") =>
            Start(new FurnitureDatabase.SqlServerFilterSettingsStore(), storeId, log);

        /// <summary>The store records from <paramref name="records"/> (PostgreSQL in the filter service on Linux, AD-F6).</summary>
        public static List<RunReport> Start(IFilterSettingsStore records, string storeId = "", string log = "filter")
        {
            if (records == null) throw new ArgumentNullException(nameof(records));
            IEnumerable<BigcommerceSetting> settings = records.GetAllAsync().GetAwaiter().GetResult();
            if (!string.IsNullOrEmpty(storeId)) settings = settings.Where(s => s.StoreId == storeId);

            return FeedRunner.Run(settings.ToList(), setting => Open(setting, log),
                (setting, report) =>
                {
                    var status = report.Ok ? "" : "Filter data: " + (report.Error ?? report.Failed.Count + " categories were not collected");
                    records.UpdateFeedRunAsync(setting.SettingsId, status, report.ToJson(), report.Ok, DateTime.Now).GetAwaiter().GetResult();
                },
                message => Program.LogIt(Program.LogType.Info, message, log));
        }

        private static FeedTarget Open(BigcommerceSetting setting, string log)
        {
            var logName = log + "_" + setting.Name;
            var api = new BcApi(setting.ClientId, setting.StoreId, setting.AccessToken, SSettings.ExportBigCommercePause,
                () => Program.LogIt(Program.LogType.Info, "Pause Req:" + SSettings.ExportBigCommercePause, logName));
            var folder = setting.WebDavPath.TrimEnd('/') + "/" + SSettings.BigcommerceSettingsTopFolderName.Trim('/') + "/";
            return new FeedTarget
            {
                Source = new RestCatalogSource(api, 3, 3000, message => Program.LogIt(Program.LogType.Info, message, logName)),
                Store = new WebDavFeedStore(folder, setting.WebDavUser, setting.WebDavToken),
            };
        }
    }
}
