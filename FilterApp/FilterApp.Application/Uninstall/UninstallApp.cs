using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;
using Microsoft.Extensions.Logging;

namespace FilterApp.Application.Uninstall;

/// <summary>
/// The uninstall callback: remove the page tags first (they hold the settings and the token), then always delete the
/// store record. A failed tag removal is logged and never keeps the record: the app is gone either way.
/// </summary>
public sealed partial class UninstallApp(IStoreRepository stores, IStorefrontSetup storefront, ILogger<UninstallApp> logger, IAdminEvents events)
{
    public async Task HandleAsync(StoreHash store, CancellationToken cancellationToken)
    {
        var record = await stores.FindAsync(store, cancellationToken).ConfigureAwait(false);
        if (record is { CanCallApi: true } &&
            !await storefront.RemoveTagsAsync(record, cancellationToken).ConfigureAwait(false))
        {
            LogTagsKept(logger, store.Value);
        }

        await stores.DeleteAsync(store, cancellationToken).ConfigureAwait(false);
        LogUninstalled(logger, store.Value);
        events.Uninstalled(store);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Store {Store}: the page tags could not be removed; the record is deleted anyway")]
    private static partial void LogTagsKept(ILogger logger, string store);

    [LoggerMessage(Level = LogLevel.Information, Message = "Store {Store} uninstalled the app")]
    private static partial void LogUninstalled(ILogger logger, string store);
}
