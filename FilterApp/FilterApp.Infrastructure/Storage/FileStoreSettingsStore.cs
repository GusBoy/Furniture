using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;
using FilterApp.Infrastructure.Options;
using FurnitureCommon.Filters;
using Microsoft.Extensions.Options;

namespace FilterApp.Infrastructure.Storage;

/// <summary>
/// settings.json under {SettingsRoot}/{store}/, written with Newtonsoft.Json in the format the generator and the legacy app
/// use. A write goes to a temporary file first and then replaces the old one, so a failure never leaves half a file.
/// </summary>
public sealed class FileStoreSettingsStore : IStoreSettingsStore
{
    public FileStoreSettingsStore(IOptions<StorageOptions> options)
    {
        throw new NotImplementedException();
    }

    public string PathFor(StoreHash store) => throw new NotImplementedException();

    public Task<FilterSettings?> ReadAsync(StoreHash store, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task WriteAsync(StoreHash store, FilterSettings settings, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<bool> CreateDefaultsIfMissingAsync(StoreHash store, CancellationToken cancellationToken) => throw new NotImplementedException();
}
