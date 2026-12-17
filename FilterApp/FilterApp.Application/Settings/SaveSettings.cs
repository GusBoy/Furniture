using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;
using FurnitureCommon.Filters;
using Microsoft.Extensions.Logging;

namespace FilterApp.Application.Settings;

/// <summary>
/// What the merchant posted. The ticks are matched to the file's lists by position, as in the legacy app
/// (the range list has duplicate ids, so ids cannot be used). Extra ticks are ignored; a missing tick keeps the file value.
/// </summary>
public sealed record SettingsForm(
    bool On,
    string? SortingValue,
    string? SearchSynonyms,
    IReadOnlyList<bool> FilterChecks,
    IReadOnlyList<bool> RangeChecks,
    string? AnalyticsMode = null);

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
/// page config (existing tags only: a store still on the old script must not get a second client).
/// </summary>
public sealed partial class SaveSettings(
    IStoreRepository stores, IStoreSettingsStore settings, IStorefrontSetup storefront, ILogger<SaveSettings> logger, IAdminEvents events)
{
    public Task<SaveSettingsResult> HandleAsync(StoreHash store, SettingsForm form, CancellationToken cancellationToken) =>
        HandleAsync(store, form, user: null, cancellationToken);

    /// <param name="user">The BigCommerce user ID of the session, for the admin events.</param>
    public async Task<SaveSettingsResult> HandleAsync(StoreHash store, SettingsForm form, string? user, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(form);

        var record = await stores.FindAsync(store, cancellationToken).ConfigureAwait(false);
        if (record is null)
        {
            return new SaveSettingsResult.NotInstalled();
        }

        var current = await settings.ReadAsync(store, cancellationToken).ConfigureAwait(false);
        if (current is null)
        {
            return new SaveSettingsResult.NotReady();
        }

        // A second read is the "before" snapshot for the admin events: current is changed in place below.
        var before = await settings.ReadAsync(store, cancellationToken).ConfigureAwait(false);

        Apply(current.FiltersViewModels, form.FilterChecks);
        Apply(current.RangesViewModels, form.RangeChecks);
        current.On = form.On;
        current.SortingValue = form.SortingValue;
        current.SearchSynonyms = form.SearchSynonyms;
        current.ApplyAnalyticsMode(form.AnalyticsMode);

        if (!SearchSynonymParser.TryParse(form.SearchSynonyms, out _, out var synonymsError))
        {
            events.SaveFailed(record, user, "synonyms");
            return new SaveSettingsResult.Invalid(current, AppMessages.NotSaved, synonymsError);
        }

        try
        {
            await settings.WriteAsync(store, current, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            LogWriteFailed(logger, e, store.Value);
            events.SaveFailed(record, user, "exception");
            return new SaveSettingsResult.Failed(current, AppMessages.SaveFailed);
        }

        LogSaved(logger, store.Value, current.On);
        events.Saved(record, user, before, current);
        if (record.CanCallApi)
        {
            await storefront.PublishConfigAsync(record, createIfMissing: false, cancellationToken).ConfigureAwait(false);
        }

        return new SaveSettingsResult.Saved();
    }

    private static void Apply(IList<CheckBoxViewModel>? boxes, IReadOnlyList<bool> ticks)
    {
        if (boxes is null)
        {
            return;
        }

        for (var i = 0; i < boxes.Count && i < ticks.Count; i++)
        {
            boxes[i].IsChecked = ticks[i];
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Store {Store} saved its settings (filters on: {On})")]
    private static partial void LogSaved(ILogger logger, string store, bool on);

    [LoggerMessage(Level = LogLevel.Error, Message = "Store {Store}: writing the settings failed")]
    private static partial void LogWriteFailed(ILogger logger, Exception exception, string store);
}
