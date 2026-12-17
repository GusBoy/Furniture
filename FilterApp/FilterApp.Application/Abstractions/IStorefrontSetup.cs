using FilterApp.Application.Stores;

namespace FilterApp.Application.Abstractions;

public enum TokenCheck
{
    /// <summary>The token in the settings file is valid, or there is no file yet.</summary>
    Unchanged,
    /// <summary>A new token was written to the settings file; the page config must be republished.</summary>
    Issued,
    /// <summary>The app was installed without the scope that issues tokens: the merchant must reinstall.</summary>
    MissingScope,
    /// <summary>BigCommerce or the file failed; logged, the next visit tries again.</summary>
    Failed,
}

/// <summary>
/// What the app does on the storefront through the BigCommerce API: the Storefront token and the two Script Manager tags.
/// Implementations never throw for platform errors; they log and report.
/// </summary>
public interface IStorefrontSetup
{
    Task<TokenCheck> EnsureTokenAsync(StoreRecord store, CancellationToken cancellationToken);

    /// <summary>
    /// Brings the config and script tags to the current settings. Tags are created only with <paramref name="createIfMissing"/>
    /// (install); a plain save must not add a second client to a store still on the old script. Returns false on failure.
    /// </summary>
    Task<bool> PublishConfigAsync(StoreRecord store, bool createIfMissing, CancellationToken cancellationToken);

    /// <summary>Removes the app's tags. Returns false on failure.</summary>
    Task<bool> RemoveTagsAsync(StoreRecord store, CancellationToken cancellationToken);
}
