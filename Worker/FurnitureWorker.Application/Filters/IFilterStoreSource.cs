namespace FurnitureWorker.Application.Filters;

/// <summary>The filter app's stores (the legacy FDatabase.GetAllFilterAppSetting).</summary>
public interface IFilterStoreSource
{
    Task<IReadOnlyList<FilterStore>> ListAsync(CancellationToken cancellationToken);
}
