using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FurnitureCommon
{
    /// <summary>
    /// The store records the filter generator reads and writes back (AD-F6). Two implementations: SQL Server
    /// (FurnitureDatabase.SqlServerFilterSettingsStore, the old FilterAppSettingsBigCommerce table, still used by the Windows hosts) and
    /// PostgreSQL (Furniture.FilterStore, schema <c>filters</c>, used by the filter service on Linux).
    /// </summary>
    public interface IFilterSettingsStore
    {
        /// <summary>One record per store; when a store has several, the preferred one (last synchronised first).</summary>
        Task<List<BigcommerceSetting>> GetAllAsync();

        /// <summary>
        /// The generator's result for one record: status and report always, the last successful build only when
        /// <paramref name="setLastSync"/> is true. No other column is written.
        /// </summary>
        Task UpdateFeedRunAsync(Guid settingsId, string currentStatus, string lastRunReport, bool setLastSync, DateTime lastSync);
    }
}
