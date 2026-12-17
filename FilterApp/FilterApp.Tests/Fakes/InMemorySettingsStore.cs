using System.Collections.Concurrent;
using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;
using FurnitureCommon.Filters;
using Newtonsoft.Json;

namespace FilterApp.Tests.Fakes;

/// <summary>The settings files in memory, stored as JSON so a test never shares an object with the code under test.</summary>
public sealed class InMemorySettingsStore : IStoreSettingsStore
{
    private readonly ConcurrentDictionary<string, string> files = new(StringComparer.OrdinalIgnoreCase);

    public bool FailOnWrite { get; set; }

    public int Writes { get; private set; }

    public void Put(string store, FilterSettings settings) => files[store] = JsonConvert.SerializeObject(settings);

    public void Remove(string store) => files.TryRemove(store, out _);

    public FilterSettings? Get(string store) =>
        files.TryGetValue(store, out var json) ? JsonConvert.DeserializeObject<FilterSettings>(json) : null;

    public Task<FilterSettings?> ReadAsync(StoreHash store, CancellationToken cancellationToken) => Task.FromResult(Get(store.Value));

    public Task WriteAsync(StoreHash store, FilterSettings settings, CancellationToken cancellationToken)
    {
        if (FailOnWrite)
        {
            throw new IOException("disk full");
        }

        Writes++;
        Put(store.Value, settings);
        return Task.CompletedTask;
    }

    public Task<bool> CreateDefaultsIfMissingAsync(StoreHash store, CancellationToken cancellationToken)
    {
        if (files.ContainsKey(store.Value))
        {
            return Task.FromResult(false);
        }

        Put(store.Value, FilterSettings.ForNewStore(store.Value));
        return Task.FromResult(true);
    }
}
