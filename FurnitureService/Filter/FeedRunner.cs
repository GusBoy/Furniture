using System;
using System.Collections.Generic;
using FurnitureCommon;
using FurnitureFeed;

namespace FurnitureService.Filter
{
    /// <summary>
    /// Stores one after another, each on its own: a store that cannot be opened, read or written ends with an error in its report and the
    /// run goes on with the next one. The result of every store (including a failed one) is handed to <c>save</c>.
    /// </summary>
    public static class FeedRunner
    {
        public static List<RunReport> Run(IEnumerable<BigcommerceSetting> settings, Func<BigcommerceSetting, FeedTarget> open,
            Action<BigcommerceSetting, RunReport> save, Action<string> log = null, Func<DateTime> utcNow = null)
        {
            log = log ?? (message => { });
            utcNow = utcNow ?? (() => DateTime.UtcNow);
            var reports = new List<RunReport>();
            foreach (var setting in settings)
            {
                RunReport report;
                try
                {
                    var target = open(setting);
                    report = FeedJob.Run(setting, target, utcNow, message => log(setting.StoreId + ": " + message));
                }
                catch (Exception ex)
                {
                    var now = utcNow();
                    report = new RunReport { StoreId = setting.StoreId, StartedAt = now, FinishedAt = now, Ok = false, Error = FirstLine(ex), LegacyFiles = setting.LegacyFiles };
                }

                try
                {
                    save(setting, report);
                }
                catch (Exception ex)
                {
                    log(setting.StoreId + ": the result was not saved: " + FirstLine(ex));
                }
                log(setting.StoreId + ": " + (report.Ok ? "done, " + report.CategoryFiles + " category files, " + report.Products + " products" : "NOT complete - " + (report.Error ?? report.Failed.Count + " categories not collected")));
                reports.Add(report);
            }
            return reports;
        }

        private static string FirstLine(Exception ex)
        {
            var text = ex.Message ?? ex.GetType().Name;
            var line = text.Split('\r', '\n')[0];
            return line.Length > 400 ? line.Substring(0, 400) : line;
        }
    }
}
