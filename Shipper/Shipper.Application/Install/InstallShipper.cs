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
    public async Task<InstallResult> HandleAsync(OAuthCallback callback, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(callback);
        var grant = await oauth.ExchangeCodeAsync(callback, cancellationToken).ConfigureAwait(false);
        if (grant is null || !StoreHash.TryParse(grant.Context, out var store))
        {
            LogRefused(callback.Context);
            return new InstallResult.Refused();
        }

        await installations.SaveAsync(new Installation(store, grant.UserId, grant.UserEmail, grant.AccessToken), cancellationToken)
            .ConfigureAwait(false);
        var session = new StoreSession(store, grant.UserId, grant.UserEmail);

        var carrierCode = options.Value.CarrierCode;
        if (!await carrier.ConnectAsync(store, grant.AccessToken, carrierCode, cancellationToken).ConfigureAwait(false))
        {
            // The legacy apps ignored this; the merchant then had a carrier with no rates and no word why.
            LogCarrierNotConnected(store.Value, carrierCode);
            return new InstallResult.CarrierNotConnected(session);
        }

        LogInstalled(store.Value);
        return new InstallResult.Installed(session);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Install refused for context {Context}")]
    private partial void LogRefused(string context);

    [LoggerMessage(Level = LogLevel.Error, Message = "Store {Store} installed, but BigCommerce did not accept carrier {Carrier}")]
    private partial void LogCarrierNotConnected(string store, string carrier);

    [LoggerMessage(Level = LogLevel.Information, Message = "Store {Store} installed the app")]
    private partial void LogInstalled(string store);
}

/// <summary>The uninstall callback (the signed payload is verified by the caller).</summary>
public sealed partial class UninstallShipper(IInstallationStore installations, ILogger<UninstallShipper> logger)
{
    public async Task HandleAsync(StoreSession session, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(session);
        await installations.RemoveAsync(session.Store, cancellationToken).ConfigureAwait(false);
        LogUninstalled(session.Store.Value);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Store {Store} uninstalled the app")]
    private partial void LogUninstalled(string store);
}
