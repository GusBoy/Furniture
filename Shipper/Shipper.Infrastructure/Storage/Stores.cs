using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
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
    public Task SaveAsync(Installation installation, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<Installation?> FindAsync(StoreHash store, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task RemoveAsync(StoreHash store, CancellationToken cancellationToken) => throw new NotImplementedException();
}

/// <summary>Boats: Settings-{store}.bin in the data folder, in the legacy JSON shape.</summary>
public sealed class FileInstallationStore(IOptions<StorageOptions> options, TimeProvider time) : IInstallationStore
{
    public Task SaveAsync(Installation installation, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<Installation?> FindAsync(StoreHash store, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task RemoveAsync(StoreHash store, CancellationToken cancellationToken) => throw new NotImplementedException();
}

/// <summary>Boats: Products-{store}.bin in the data folder, in the legacy JSON shape.</summary>
public sealed class FileStoreProductCatalog(IOptions<StorageOptions> options) : IStoreProductCatalog
{
    public Task<IReadOnlyList<StoredProduct>> GetAsync(StoreHash store, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task SaveAsync(StoreHash store, IReadOnlyList<StoredProduct> products, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}

/// <summary>Furniture: the zip list file (legacy App_Data/ziprange.txt), one zip per line.</summary>
public sealed class ZipListFile(IOptions<ShipperOptions> options) : ILocalDeliveryZones
{
    public bool Contains(string zip) => throw new NotImplementedException();
}

internal static class DataPaths
{
    public static string Resolve(string path) => Path.GetFullPath(path, AppContext.BaseDirectory);
}
