using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FurnitureCommon;

namespace FurnitureDatabase
{
    /// <summary>The filter records in SQL Server (FilterAppSettingsBigCommerce), through the same FDatabase queries as before.</summary>
    public sealed class SqlServerFilterSettingsStore : IFilterSettingsStore
    {
        public Task<List<BigcommerceSetting>> GetAllAsync() => new FDatabase().GetAllFilterAppSettingAsync();

        public Task UpdateFeedRunAsync(Guid settingsId, string currentStatus, string lastRunReport, bool setLastSync, DateTime lastSync) =>
            new FDatabase().UpdateFilterAppFeedRun(settingsId, currentStatus, lastRunReport, setLastSync, lastSync);
    }
}
