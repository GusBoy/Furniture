using FurnitureCommon;
using FurnitureWorker.Application.Filters;

namespace FurnitureWorker.Infrastructure.Legacy;

/// <summary>
/// The filter app's stores, one record per store, from <see cref="IFilterSettingsStore"/>: PostgreSQL in the filter-only worker
/// (AD-F6), SQL Server (FDatabase.GetAllFilterAppSettingAsync) in the full worker.
/// </summary>
public sealed class LegacyFilterStores(IFilterSettingsStore records) : IFilterStoreSource
{
    public async Task<IReadOnlyList<FilterStore>> ListAsync(CancellationToken cancellationToken)
    {
        var rows = await records.GetAllAsync().WaitAsync(cancellationToken).ConfigureAwait(false);
        return rows.Select(ToFilterStore).ToList();
    }

    internal static FilterStore ToFilterStore(BigcommerceSetting row) => new(
        row.StoreId, row.Name, row.Domain, row.WebDavPath, row.Logins, row.DontAddCatsToFilter, row.DontLoadProductsFromSubCats);
}
