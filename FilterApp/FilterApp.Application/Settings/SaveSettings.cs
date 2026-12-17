using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;
using FurnitureCommon.Filters;
using Microsoft.Extensions.Logging;

namespace FilterApp.Application.Settings;

/// <summary>
/// What the merchant posted. The ticks are matched to the file's lists by position, as in the legacy app
/// (the range list has duplicate ids, so ids cannot be used). Extra or missing ticks are ignored.
/// </summary>
public sealed record SettingsForm(
    bool On,
    string? SortingValue,
    string? SearchSynonyms,
    IReadOnlyList<bool> FilterChecks,
    IReadOnlyList<bool> RangeChecks);

public abstract record SaveSettingsResult
{
    private SaveSettingsResult()
    {
    }

    public sealed record Saved : SaveSettingsResult;

    public sealed record NotInstalled : SaveSettingsResult;

    /// <summary>No settings file yet; nothing was saved.</summary>
    public sealed record NotReady : SaveSettingsResult;

    /// <summary>The synonyms break a limit: nothing was saved, the form comes back with what was typed.</summary>
    public sealed record Invalid(FilterSettings Settings, string Message, string SynonymsError) : SaveSettingsResult;

    public sealed record Failed(FilterSettings Settings, string Message) : SaveSettingsResult;
}

/// <summary>
/// Saving the form: apply the ticks, the switch, the sorting and the synonyms to the settings file, then republish the
/// page config (existing tags only).
/// </summary>
public sealed class SaveSettings
{
    public SaveSettings(IStoreRepository stores, IStoreSettingsStore settings, IStorefrontSetup storefront, ILogger<SaveSettings> logger)
    {
        throw new NotImplementedException();
    }

    public Task<SaveSettingsResult> HandleAsync(StoreHash store, SettingsForm form, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
