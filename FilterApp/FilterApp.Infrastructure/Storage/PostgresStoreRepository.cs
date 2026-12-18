using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;
using Furniture.FilterStore;

namespace FilterApp.Infrastructure.Storage;

/// <summary>
/// The store records in PostgreSQL, schema <c>filters</c> (AD-F6), the table the filter service reads. Login in role
/// <c>filters_app</c>. Same rules as the SQL Server version: an install refreshes only token and installer.
/// </summary>
public sealed class PostgresStoreRepository(PostgresFilterStore records) : IStoreRepository
{
    public async Task<StoreRecord?> FindAsync(StoreHash store, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        var row = await records.FindAsync(store.Value, cancellationToken).ConfigureAwait(false);
        return row is null ? null : new StoreRecord(store, row.ClientId ?? string.Empty, row.AccessToken ?? string.Empty, row.UserId, row.UserEmail);
    }

    public async Task<UpsertOutcome> SaveInstallationAsync(StoreRecord installation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(installation);
        var result = await records.SaveInstallAsync(
            new FilterStoreInstall(installation.Store.Value, installation.ClientId, installation.AccessToken, installation.UserId, installation.UserEmail),
            cancellationToken).ConfigureAwait(false);
        return result switch
        {
            FilterStoreInstallResult.Inserted => UpsertOutcome.Inserted,
            FilterStoreInstallResult.TokenChanged => UpsertOutcome.TokenChanged,
            _ => UpsertOutcome.Unchanged,
        };
    }

    public Task DeleteAsync(StoreHash store, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        return records.DeleteAsync(store.Value, cancellationToken);
    }

    public Task<bool> PingAsync(CancellationToken cancellationToken) => records.PingAsync(cancellationToken);
}
