using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;
using FurnitureCommon.Filters;

namespace FilterApp.Application.Settings;

public enum SettingsPageState
{
    /// <summary>No store record: the merchant has to install again.</summary>
    NotInstalled,
    /// <summary>Installed, but there is no settings file yet.</summary>
    NotReady,
    /// <summary>The form can be shown.</summary>
    Ready,
}

/// <param name="Settings">The settings to show; null unless <see cref="State"/> is Ready.</param>
/// <param name="Message">A message above the form, or null.</param>
public sealed record SettingsPage(SettingsPageState State, FilterSettings? Settings, string? Message);

/// <summary>
/// Opening the app: the store record must exist; the Storefront token is issued or renewed when needed (and the page
/// config republished, without creating tags); the form shows what the settings file holds. The page never depends on
/// the update service, only on the record and the file.
/// </summary>
public sealed class OpenSettings(IStoreRepository stores, IStoreSettingsStore settings, IStorefrontSetup storefront, IAdminEvents events)
{
    public Task<SettingsPage> HandleAsync(StoreHash store, CancellationToken cancellationToken) =>
        HandleAsync(store, user: null, cancellationToken);

    /// <param name="user">The BigCommerce user ID of the session, for the admin events.</param>
    public async Task<SettingsPage> HandleAsync(StoreHash store, string? user, CancellationToken cancellationToken)
    {
        var record = await stores.FindAsync(store, cancellationToken).ConfigureAwait(false);
        if (record is null)
        {
            return new SettingsPage(SettingsPageState.NotInstalled, null, AppMessages.NotInstalled);
        }

        string? tokenMessage = null;
        if (record.CanCallApi)
        {
            var token = await storefront.EnsureTokenAsync(record, cancellationToken).ConfigureAwait(false);
            if (token == TokenCheck.Issued)
            {
                await storefront.PublishConfigAsync(record, createIfMissing: false, cancellationToken).ConfigureAwait(false);
            }
            else if (token == TokenCheck.MissingScope)
            {
                tokenMessage = AppMessages.MissingScope;
                events.TokenProblem(record, "missing_scope");
            }
            else if (token == TokenCheck.Failed)
            {
                events.TokenProblem(record, "failed");
            }
        }

        var current = await settings.ReadAsync(store, cancellationToken).ConfigureAwait(false);
        events.Opened(record, user, settingsReady: current is not null);
        return current is null
            ? new SettingsPage(SettingsPageState.NotReady, null, tokenMessage ?? AppMessages.NotReady)
            : new SettingsPage(SettingsPageState.Ready, current, tokenMessage);
    }
}
