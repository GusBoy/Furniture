using FilterApp.Application.Stores;

namespace FilterApp.Application.Abstractions;

/// <summary>The store records (FilterAppSettingsBigCommerce on SQL Server until phase 11).</summary>
public interface IStoreRepository
{
    Task<StoreRecord?> FindAsync(StoreHash store, CancellationToken cancellationToken);

    /// <summary>Insert or refresh the record of an install. Only token and installer change on an existing record.</summary>
    Task<UpsertOutcome> SaveInstallationAsync(StoreRecord installation, CancellationToken cancellationToken);

    Task DeleteAsync(StoreHash store, CancellationToken cancellationToken);

    /// <summary>For the health check: true when the store is reachable.</summary>
    Task<bool> PingAsync(CancellationToken cancellationToken);
}
