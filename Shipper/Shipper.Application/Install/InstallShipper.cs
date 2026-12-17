using BigCommerce.Apps.Auth;
using BigCommerce.Apps.Stores;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shipper.Application.Options;

namespace Shipper.Application.Install;

public abstract record InstallResult
{
    private InstallResult()
    {
    }

    public sealed record Installed(StoreSession Session) : InstallResult;

    /// <summary>BigCommerce refused the code (or could not be reached).</summary>
    public sealed record Refused : InstallResult;

    /// <summary>The install is saved, but the carrier could not be registered, so the store gets no rates yet.</summary>
    public sealed record CarrierNotConnected(StoreSession Session) : InstallResult;
}

/// <summary>The install callback: code → token, save the store, register the carrier.</summary>
public sealed partial class InstallShipper(
    IBigCommerceOAuthClient oauth,
    IInstallationStore installations,
    ICarrierConnector carrier,
    IOptions<ShipperOptions> options,
    ILogger<InstallShipper> logger)
{
    public Task<InstallResult> HandleAsync(OAuthCallback callback, CancellationToken cancellationToken) => throw new NotImplementedException();
}

/// <summary>The uninstall callback (the signed payload is verified by the caller).</summary>
public sealed partial class UninstallShipper(IInstallationStore installations, ILogger<UninstallShipper> logger)
{
    public Task HandleAsync(StoreSession session, CancellationToken cancellationToken) => throw new NotImplementedException();
}
