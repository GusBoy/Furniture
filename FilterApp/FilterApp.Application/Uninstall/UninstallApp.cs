using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;
using Microsoft.Extensions.Logging;

namespace FilterApp.Application.Uninstall;

/// <summary>
/// The uninstall callback: remove the page tags first (they hold the settings and the token), then always delete the
/// store record. A failed tag removal is logged and never keeps the record: the app is gone either way.
/// </summary>
public sealed class UninstallApp
{
    public UninstallApp(IStoreRepository stores, IStorefrontSetup storefront, ILogger<UninstallApp> logger)
    {
        throw new NotImplementedException();
    }

    public Task HandleAsync(StoreHash store, CancellationToken cancellationToken) => throw new NotImplementedException();
}
