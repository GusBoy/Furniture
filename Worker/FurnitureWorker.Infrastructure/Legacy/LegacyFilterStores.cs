using FurnitureCommon;
using FurnitureDatabase;
using FurnitureWorker.Application.Filters;

namespace FurnitureWorker.Infrastructure.Legacy;

/// <summary>The filter app's stores (FDatabase.GetAllFilterAppSettingAsync, one row per store).</summary>
public sealed class LegacyFilterStores : IFilterStoreSource
{
    public async Task<IReadOnlyList<FilterStore>> ListAsync(CancellationToken cancellationToken)
    {
        var rows = await new FDatabase().GetAllFilterAppSettingAsync().WaitAsync(cancellationToken).ConfigureAwait(false);
        return rows.Select(ToFilterStore).ToList();
    }

    internal static FilterStore ToFilterStore(BigcommerceSetting row) => new(
        row.StoreId, row.Name, row.Domain, row.WebDavPath, row.Logins, row.DontAddCatsToFilter, row.DontLoadProductsFromSubCats);
}
