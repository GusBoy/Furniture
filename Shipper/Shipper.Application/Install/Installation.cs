using BigCommerce.Apps.Stores;

namespace Shipper.Application.Install;

/// <summary>An installed store and its API token (legacy ShippingAppSettingsBigCommerce).</summary>
public sealed record Installation(StoreHash Store, string UserId, string? UserEmail, string AccessToken);

public interface IInstallationStore
{
    /// <summary>Saves the install; a second install of the same store replaces the first.</summary>
    Task SaveAsync(Installation installation, CancellationToken cancellationToken);

    Task<Installation?> FindAsync(StoreHash store, CancellationToken cancellationToken);

    /// <summary>Forgets the store (furniture: deletes the row; boats: renames the settings file with a timestamp).</summary>
    Task RemoveAsync(StoreHash store, CancellationToken cancellationToken);
}

/// <summary>Registers our carrier in the store (BigCommerce v2/shipping/carrier/connection).</summary>
public interface ICarrierConnector
{
    /// <summary>True when BigCommerce accepted the connection (HTTP 204).</summary>
    Task<bool> ConnectAsync(StoreHash store, string accessToken, string carrierCode, CancellationToken cancellationToken);
}
