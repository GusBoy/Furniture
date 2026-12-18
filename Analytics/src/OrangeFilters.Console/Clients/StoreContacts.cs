using Npgsql;
using OrangeFilters.Analytics.Reports;

namespace OrangeFilters.ConsoleApp.Clients;

/// <summary>
/// The owner's contact for a client card, read live from the filter service's database (filters.store.user_email by store_id, the
/// store hash). Never copied into the analytics database or a CSV (Gus's decision, 2026-12-17). An implementation answers
/// <see cref="StoreContact.Unknown"/> when it does not know the store.
/// </summary>
public interface IStoreContacts
{
    Task<StoreContact> ContactAsync(string storeHash, CancellationToken ct);
}

/// <summary>
/// A reader that knows no contacts: every card says "контакт недоступен" (the specs' default).
/// </summary>
public sealed class NoStoreContacts : IStoreContacts
{
    public Task<StoreContact> ContactAsync(string storeHash, CancellationToken ct) => Task.FromResult(StoreContact.Unknown);
}

/// <summary>
/// Reads the owner's e-mail from the filter service's own table, filters.store in the shared PostgreSQL (design, decision 36; the
/// schema belongs to the filter service, which creates and migrates it). The console's analytics_admin login is granted the group
/// role filters_contacts, and every read switches to that role for one read-only transaction: SELECT on store_id, name, domain and
/// user_email and nothing else, so the console can never read a store's tokens, even through a bug in this SQL. When the schema is
/// not there yet the read fails and the card shows "контакт недоступен", as for any failure of this reader.
/// </summary>
public sealed class FilterStoreContacts(NpgsqlDataSource source) : IStoreContacts
{
    /// <summary>The filter service's role that sees owner contacts and never tokens (its migration 20261218090000_Initial).</summary>
    internal const string Role = "filters_contacts";

    internal const string Sql = "SELECT user_email FROM filters.store WHERE store_id = @store";

    /// <summary>Run before <see cref="Sql"/> in the same transaction; each SET LOCAL ends with it.</summary>
    internal static readonly string[] Setup =
        ["SET TRANSACTION READ ONLY", $"SET LOCAL ROLE {Role}", $"SET LOCAL statement_timeout = {TimeoutSeconds * 1000}"];

    /// <summary>The card waits at most this long for the read; a slow database leaves the contact out, not the card.</summary>
    internal const int TimeoutSeconds = 3;

    internal const int MaxStoreHash = 64;

    public async Task<StoreContact> ContactAsync(string storeHash, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(storeHash) || storeHash.Length > MaxStoreHash)
            return StoreContact.Unknown;
        await using var connection = await source.OpenConnectionAsync(ct).ConfigureAwait(false);
        // never committed: SET LOCAL ends with the transaction, so the pooled connection goes back as analytics_admin
        await using var transaction = await connection.BeginTransactionAsync(ct).ConfigureAwait(false);
        await using var batch = new NpgsqlBatch(connection, transaction) { Timeout = TimeoutSeconds };
        foreach (var setup in Setup)
            batch.BatchCommands.Add(new NpgsqlBatchCommand(setup));
        batch.BatchCommands.Add(new NpgsqlBatchCommand(Sql) { Parameters = { new NpgsqlParameter("store", storeHash) } });
        var email = await batch.ExecuteScalarAsync(ct).ConfigureAwait(false) as string;
        return string.IsNullOrWhiteSpace(email) ? StoreContact.Unknown : new StoreContact(email.Trim());
    }
}
