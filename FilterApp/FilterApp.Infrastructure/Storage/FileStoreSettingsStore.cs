using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;
using FilterApp.Infrastructure.Options;
using FurnitureCommon.Filters;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;

namespace FilterApp.Infrastructure.Storage;

/// <summary>
/// settings.json under {SettingsRoot}/{store}/, written with Newtonsoft.Json in the format the generator and the legacy app
/// use. A write goes to a temporary file first and then replaces the old one, so a failure never leaves half a file.
/// The store hash is letters and digits only, so the path cannot leave the root.
/// </summary>
public sealed class FileStoreSettingsStore(IOptions<StorageOptions> options) : IStoreSettingsStore
{
    private const string FileName = "settings.json";

    private readonly string root = Path.GetFullPath(options.Value.SettingsRoot);

    public string PathFor(StoreHash store)
    {
        ArgumentNullException.ThrowIfNull(store);
        return Path.Combine(root, store.Value, FileName);
    }

    public async Task<FilterSettings?> ReadAsync(StoreHash store, CancellationToken cancellationToken)
    {
        var path = PathFor(store);
        if (!File.Exists(path))
        {
            return null;
        }

        var json = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        return JsonConvert.DeserializeObject<FilterSettings>(json);
    }

    public async Task WriteAsync(StoreHash store, FilterSettings settings, CancellationToken cancellationToken)
    {
        var path = PathFor(store);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllTextAsync(temp, JsonConvert.SerializeObject(settings), cancellationToken).ConfigureAwait(false);
            File.Move(temp, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temp))
            {
                File.Delete(temp);
            }
        }
    }

    /// <summary>The file appears only if none exists at the moment of the move, so a reinstall never overwrites a save.</summary>
    public async Task<bool> CreateDefaultsIfMissingAsync(StoreHash store, CancellationToken cancellationToken)
    {
        var path = PathFor(store);
        if (File.Exists(path))
        {
            return false;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            var json = JsonConvert.SerializeObject(FilterSettings.ForNewStore(store.Value));
            await File.WriteAllTextAsync(temp, json, cancellationToken).ConfigureAwait(false);
            try
            {
                File.Move(temp, path, overwrite: false);
                return true;
            }
            catch (IOException) when (File.Exists(path))
            {
                return false;
            }
        }
        finally
        {
            if (File.Exists(temp))
            {
                File.Delete(temp);
            }
        }
    }
}
