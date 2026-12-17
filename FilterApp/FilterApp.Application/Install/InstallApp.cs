using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;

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
/// create the page tags and send one notification. Only the code exchange and saving the record can fail the install.
/// </summary>
public sealed class InstallApp
{
    public InstallApp(
        IBigCommerceOAuthClient oauth,
        IStoreRepository stores,
        IStoreSettingsStore settings,
        IStorefrontSetup storefront,
        IAppInstalledNotifier notifier,
        InstallNotificationService notifications,
        Microsoft.Extensions.Logging.ILogger<InstallApp> logger)
    {
        throw new NotImplementedException();
    }

    public Task<InstallResult> HandleAsync(OAuthCallback callback, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
