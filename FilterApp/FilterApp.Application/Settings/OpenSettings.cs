using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;
using FurnitureCommon.Filters;
using Microsoft.Extensions.Logging;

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
/// config republished, without creating tags); the form shows what the settings file holds.
/// </summary>
public sealed class OpenSettings
{
    public OpenSettings(IStoreRepository stores, IStoreSettingsStore settings, IStorefrontSetup storefront, ILogger<OpenSettings> logger)
    {
        throw new NotImplementedException();
    }

    public Task<SettingsPage> HandleAsync(StoreHash store, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
