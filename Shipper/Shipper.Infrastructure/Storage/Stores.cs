using System.Data;
using System.Globalization;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Shipper.Application.Install;
using Shipper.Application.Options;
using Shipper.Application.Rates;
using Shipper.Application.Shipments;
using Shipper.Infrastructure.Options;

namespace Shipper.Infrastructure.Storage;

public sealed class SqlConnectionFactory(string connectionString)
{
    public async Task<SqlConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var connection = new SqlConnection(connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }
}

/// <summary>Furniture: the ShippingAppSettingsBigCommerce table.</summary>
public sealed class SqlInstallationStore(SqlConnectionFactory connections) : IInstallationStore
{
    public async Task SaveAsync(Installation installation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(installation);
        var connection = await connections.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using (connection.ConfigureAwait(false))
        {
            // Install is an upsert by store: a reinstall (or a new owner) replaces the row.
            using var update = connection.CreateCommand();
            update.CommandText =
                "UPDATE ShippingAppSettingsBigCommerce SET UserId = @UserId, UserEmail = @UserEmail, AccessToken = @AccessToken WHERE StoreId = @StoreId";
            AddInstallation(update, installation);
            var changed = await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            if (changed > 0)
            {
                return;
            }

            using var insert = connection.CreateCommand();
            insert.CommandText =
                "INSERT INTO ShippingAppSettingsBigCommerce (UserId, StoreId, UserEmail, AccessToken) VALUES (@UserId, @StoreId, @UserEmail, @AccessToken)";
            AddInstallation(insert, installation);
            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task<Installation?> FindAsync(StoreHash store, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        var connection = await connections.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using (connection.ConfigureAwait(false))
        {
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT TOP 1 UserId, StoreId, UserEmail, AccessToken FROM ShippingAppSettingsBigCommerce WHERE StoreId = @StoreId";
            command.Parameters.Add(new SqlParameter("@StoreId", SqlDbType.NVarChar, 100) { Value = store.Value });
            var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            await using (reader.ConfigureAwait(false))
            {
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    return null;
                }

                return new Installation(
                    store,
                    Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture) ?? string.Empty,
                    reader.IsDBNull(2) ? null : reader.GetString(2),
                    reader.IsDBNull(3) ? string.Empty : reader.GetString(3));
            }
        }
    }

    public async Task RemoveAsync(StoreHash store, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        var connection = await connections.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using (connection.ConfigureAwait(false))
        {
            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM ShippingAppSettingsBigCommerce WHERE StoreId = @StoreId";
            command.Parameters.Add(new SqlParameter("@StoreId", SqlDbType.NVarChar, 100) { Value = store.Value });
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private static void AddInstallation(SqlCommand command, Installation installation)
    {
        command.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = LegacyUserId(installation.UserId) });
        command.Parameters.Add(new SqlParameter("@StoreId", SqlDbType.NVarChar, 100) { Value = installation.Store.Value });
        command.Parameters.Add(new SqlParameter("@UserEmail", SqlDbType.NVarChar, 255) { Value = (object?)installation.UserEmail ?? DBNull.Value });
        command.Parameters.Add(new SqlParameter("@AccessToken", SqlDbType.NVarChar, 255) { Value = installation.AccessToken });
    }

    internal static int LegacyUserId(string userId) =>
        int.TryParse(userId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) ? id : 0;
}

/// <summary>Boats: Settings-{store}.bin in the data folder, in the legacy JSON shape.</summary>
public sealed class FileInstallationStore(IOptions<StorageOptions> options, TimeProvider time) : IInstallationStore
{
    public async Task SaveAsync(Installation installation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(installation);
        var file = new SettingsFile
        {
            UserId = SqlInstallationStore.LegacyUserId(installation.UserId),
            StoreId = installation.Store.Value,
            UserEmail = installation.UserEmail,
            AccessToken = installation.AccessToken,
        };
        await LegacyJson.WriteAsync(PathOf(installation.Store), file, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Installation?> FindAsync(StoreHash store, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        var file = await LegacyJson.ReadAsync<SettingsFile>(PathOf(store), cancellationToken).ConfigureAwait(false);
        return file is null
            ? null
            : new Installation(store, file.UserId.ToString(CultureInfo.InvariantCulture), file.UserEmail, file.AccessToken ?? string.Empty);
    }

    public Task RemoveAsync(StoreHash store, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        var path = PathOf(store);
        if (File.Exists(path))
        {
            // Legacy: Settings-{store}_{timestamp}.bin; its timestamp had ':' in it, which Windows does not allow in a file name.
            var stamp = time.GetUtcNow().ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
            File.Move(path, Path.Combine(Folder, $"Settings-{store.Value}_{stamp}.bin"), overwrite: true);
        }

        return Task.CompletedTask;
    }

    private string Folder => DataPaths.Resolve(options.Value.DataPath);

    private string PathOf(StoreHash store) => Path.Combine(Folder, $"Settings-{store.Value}.bin");

    private sealed class SettingsFile
    {
        public int UserId { get; set; }

        public string? StoreId { get; set; }

        public string? UserEmail { get; set; }

        public string? AccessToken { get; set; }
    }
}

/// <summary>Boats: Products-{store}.bin in the data folder, in the legacy JSON shape.</summary>
public sealed class FileStoreProductCatalog(IOptions<StorageOptions> options) : IStoreProductCatalog
{
    public async Task<IReadOnlyList<StoredProduct>> GetAsync(StoreHash store, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        var rows = await LegacyJson.ReadAsync<List<ProductFile>>(PathOf(store), cancellationToken).ConfigureAwait(false);
        return rows is null
            ? []
            : rows.Select(r => new StoredProduct(
                    r.id,
                    r.sku ?? string.Empty,
                    r.name,
                    r.price,
                    r.weight,
                    r.width,
                    r.depth,
                    r.height,
                    r.cost_price,
                    r.upc,
                    r.custom_url is null ? null : new StoredProductUrl(r.custom_url.url, r.custom_url.is_customized)))
                .ToList();
    }

    public Task SaveAsync(StoreHash store, IReadOnlyList<StoredProduct> products, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(products);
        var rows = products.Select(p => new ProductFile
        {
            id = p.Id,
            name = p.Name,
            price = p.Price,
            weight = p.Weight,
            sku = p.Sku,
            width = p.Width,
            depth = p.Depth,
            height = p.Height,
            cost_price = p.CostPrice,
            upc = p.Upc,
            custom_url = p.CustomUrl is null ? null : new ProductUrlFile { url = p.CustomUrl.Url, is_customized = p.CustomUrl.IsCustomized },
        }).ToList();
        return LegacyJson.WriteAsync(PathOf(store), rows, cancellationToken);
    }

    private string PathOf(StoreHash store) => Path.Combine(DataPaths.Resolve(options.Value.DataPath), $"Products-{store.Value}.bin");

    // The legacy ProductViewModel, property names and order included, so files move between the old and new site.
#pragma warning disable IDE1006, SA1300, CA1707
    private sealed class ProductFile
    {
        public int id { get; set; }

        public string? name { get; set; }

        public string? price { get; set; }

        public JToken? images { get; set; }

        public double weight { get; set; }

        public string? sku { get; set; }

        public double width { get; set; }

        public double depth { get; set; }

        public double height { get; set; }

        public float? cost_price { get; set; }

        public string? upc { get; set; }

        public ProductUrlFile? custom_url { get; set; }
    }

    private sealed class ProductUrlFile
    {
        public string? url { get; set; }

        public bool is_customized { get; set; }
    }
#pragma warning restore IDE1006, SA1300, CA1707
}

/// <summary>Furniture: the zip list file (legacy App_Data/ziprange.txt), one zip per line.</summary>
public sealed class ZipListFile(IOptions<ShipperOptions> options) : ILocalDeliveryZones
{
    private readonly Lazy<HashSet<string>> zips = new(() => Load(options.Value.LocalDelivery.ZipListPath));

    public bool Contains(string zip) => !string.IsNullOrWhiteSpace(zip) && zips.Value.Contains(zip.Trim());

    private static HashSet<string> Load(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return [];
        }

        var full = DataPaths.Resolve(path);
        return File.Exists(full)
            ? File.ReadLines(full).Select(l => l.Trim()).Where(l => l.Length > 0).ToHashSet(StringComparer.Ordinal)
            : [];
    }
}

internal static class DataPaths
{
    public static string Resolve(string path) => Path.GetFullPath(path, AppContext.BaseDirectory);
}

/// <summary>The legacy FileStorageService's JSON: Newtonsoft, indented, nulls left out. Writes go through a temp file.</summary>
internal static class LegacyJson
{
    private static readonly JsonSerializerSettings Settings = new()
    {
        Formatting = Formatting.Indented,
        NullValueHandling = NullValueHandling.Ignore,
    };

    public static async Task<T?> ReadAsync<T>(string path, CancellationToken cancellationToken)
        where T : class
    {
        if (!File.Exists(path))
        {
            return null;
        }

        var json = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        return JsonConvert.DeserializeObject<T>(json, Settings);
    }

    public static async Task WriteAsync<T>(string path, T value, CancellationToken cancellationToken)
    {
        var folder = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(folder);
        var temp = Path.Combine(folder, "." + Path.GetFileName(path) + "." + Guid.NewGuid().ToString("N") + ".tmp");
        await File.WriteAllTextAsync(temp, JsonConvert.SerializeObject(value, Settings), cancellationToken).ConfigureAwait(false);
        File.Move(temp, path, overwrite: true);
    }
}
