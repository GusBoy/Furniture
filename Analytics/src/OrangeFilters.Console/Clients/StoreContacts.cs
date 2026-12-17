using OrangeFilters.Analytics.Reports;

namespace OrangeFilters.ConsoleApp.Clients;

/// <summary>
/// The owner's contact for a client card, read live from the app database (FilterAppSettingsBigCommerce.UserEmail by StoreId, the
/// store hash). Never copied into the analytics database or a CSV (Gus's decision, 2026-12-17). An implementation answers
/// <see cref="StoreContact.Unknown"/> when it does not know the store.
/// </summary>
public interface IStoreContacts
{
    Task<StoreContact> ContactAsync(string storeHash, CancellationToken ct);
}

/// <summary>
/// The default until the console has a read-only login to the app database: every card says "контакт недоступен". The reader of
/// the app's SQL Server needs Microsoft.Data.SqlClient in the analytics packages, which waits for Gus's go-ahead.
/// </summary>
public sealed class NoStoreContacts : IStoreContacts
{
    public Task<StoreContact> ContactAsync(string storeHash, CancellationToken ct) => Task.FromResult(StoreContact.Unknown);
}
