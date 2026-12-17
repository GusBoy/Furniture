using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;
using Microsoft.Extensions.Logging;

namespace FilterApp.Application.Install;

public abstract record InstallResult
{
    private InstallResult()
    {
    }

    /// <param name="Session">Who installed; the web layer signs them in.</param>
    /// <param name="Message">A message for the next page (missing scope), or null.</param>
    public sealed record Installed(StoreSession Session, string? Message) : InstallResult;

    public sealed record Failed(string Message) : InstallResult;
}

/// <summary>
/// The OAuth callback: exchange the code, save the store, give it default settings, issue the Storefront token,
/// create the page tags and send one notification. Only the code exchange and saving the record can fail the install;
/// the storefront steps and the notification are retried by later visits or are not essential.
/// </summary>
public sealed partial class InstallApp(
    IBigCommerceOAuthClient oauth,
    IStoreRepository stores,
    IStoreSettingsStore settings,
    IStorefrontSetup storefront,
    IAppInstalledNotifier notifier,
    InstallNotificationService notifications,
    ILogger<InstallApp> logger,
    IAdminEvents events)
{
    public async Task<InstallResult> HandleAsync(OAuthCallback callback, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(callback);

        var grant = await oauth.ExchangeCodeAsync(callback, cancellationToken).ConfigureAwait(false);
        if (grant is null)
        {
            return new InstallResult.Failed(AppMessages.InstallFailed);
        }

        if (!StoreHash.TryParse(grant.Context, out var store))
        {
            LogBadContext(logger);
            return new InstallResult.Failed(AppMessages.InstallFailed);
        }

        var record = new StoreRecord(store, grant.ClientId, grant.AccessToken, grant.UserId, grant.UserEmail);
        var upsert = await stores.SaveInstallationAsync(record, cancellationToken).ConfigureAwait(false);
        LogInstalled(logger, store.Value, upsert);

        try
        {
            if (await settings.CreateDefaultsIfMissingAsync(store, cancellationToken).ConfigureAwait(false))
            {
                LogDefaultsCreated(logger, store.Value);
            }
        }
        catch (IOException e)
        {
            // The store is installed; the form says "not ready" until a file exists.
            LogDefaultsFailed(logger, e, store.Value);
        }

        string? message = null;
        var token = await storefront.EnsureTokenAsync(record, cancellationToken).ConfigureAwait(false);
        if (token == TokenCheck.Issued)
        {
            await storefront.PublishConfigAsync(record, createIfMissing: false, cancellationToken).ConfigureAwait(false);
        }
        else if (token == TokenCheck.MissingScope)
        {
            message = AppMessages.MissingScope;
        }

        // Install is the one place that creates the page tags.
        await storefront.PublishConfigAsync(record, createIfMissing: true, cancellationToken).ConfigureAwait(false);

        var notified = await notifications.NotifyAsync(
            store, upsert, ct => notifier.SendAsync(record, ct), cancellationToken).ConfigureAwait(false);
        LogNotification(logger, store.Value, notified);
        events.Installed(record);

        return new InstallResult.Installed(new StoreSession(store, grant.UserId, grant.UserEmail), message);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Install refused: BigCommerce returned a context that is not a store hash")]
    private static partial void LogBadContext(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Store {Store} installed the app ({Upsert})")]
    private static partial void LogInstalled(ILogger logger, string store, UpsertOutcome upsert);

    [LoggerMessage(Level = LogLevel.Information, Message = "Store {Store} got default settings")]
    private static partial void LogDefaultsCreated(ILogger logger, string store);

    [LoggerMessage(Level = LogLevel.Error, Message = "Store {Store}: writing the default settings failed")]
    private static partial void LogDefaultsFailed(ILogger logger, Exception exception, string store);

    [LoggerMessage(Level = LogLevel.Information, Message = "Store {Store}: install notification {Outcome}")]
    private static partial void LogNotification(ILogger logger, string store, InstallNotifyOutcome outcome);
}
