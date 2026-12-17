using System.Collections.Concurrent;
using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;

namespace FilterApp.Tests.Fakes;

/// <summary>The store table in memory, with the legacy upsert rules (one record per store, token decides the outcome).</summary>
public sealed class InMemoryStoreRepository : IStoreRepository
{
    private readonly ConcurrentDictionary<string, StoreRecord> records = new(StringComparer.OrdinalIgnoreCase);

    public bool FailOnSave { get; set; }

    public bool Reachable { get; set; } = true;

    public List<string> Deleted { get; } = [];

    public void Add(StoreRecord record) => records[record.Store.Value] = record;

    public StoreRecord? Get(string store) => records.TryGetValue(store, out var record) ? record : null;

    public Task<StoreRecord?> FindAsync(StoreHash store, CancellationToken cancellationToken) =>
        Task.FromResult(Get(store.Value));

    public Task<UpsertOutcome> SaveInstallationAsync(StoreRecord installation, CancellationToken cancellationToken)
    {
        if (FailOnSave)
        {
            throw new InvalidOperationException("database down");
        }

        var outcome = records.TryGetValue(installation.Store.Value, out var existing)
            ? existing.AccessToken == installation.AccessToken ? UpsertOutcome.Unchanged : UpsertOutcome.TokenChanged
            : UpsertOutcome.Inserted;
        records[installation.Store.Value] = installation;
        return Task.FromResult(outcome);
    }

    public Task DeleteAsync(StoreHash store, CancellationToken cancellationToken)
    {
        records.TryRemove(store.Value, out _);
        Deleted.Add(store.Value);
        return Task.CompletedTask;
    }

    public Task<bool> PingAsync(CancellationToken cancellationToken) => Task.FromResult(Reachable);
}
