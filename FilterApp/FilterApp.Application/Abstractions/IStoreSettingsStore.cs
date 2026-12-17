using FilterApp.Application.Stores;
using FurnitureCommon.Filters;

namespace FilterApp.Application.Abstractions;

/// <summary>The per-store settings.json the generator, the storefront config and this app share.</summary>
public interface IStoreSettingsStore
{
    /// <summary>The settings, or null when the store has no file yet.</summary>
    Task<FilterSettings?> ReadAsync(StoreHash store, CancellationToken cancellationToken);

    /// <summary>Replaces the file; a failed write leaves the old file in place.</summary>
    Task WriteAsync(StoreHash store, FilterSettings settings, CancellationToken cancellationToken);

    /// <summary>Writes <see cref="FilterSettings.ForNewStore"/> when no file exists. Returns true when it created one.</summary>
    Task<bool> CreateDefaultsIfMissingAsync(StoreHash store, CancellationToken cancellationToken);
}
