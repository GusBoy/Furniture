using FilterApp.Application.Settings;

namespace FilterApp.Web.Models;

/// <summary>
/// What the form posts. Only these fields bind (no store id: the store comes from the session). The checkboxes post
/// "true" plus a hidden "false", and the first value wins, so an unticked box binds false.
/// </summary>
public sealed class SettingsInput
{
    public bool On { get; set; }

    public string? SortingValue { get; set; }

    public string? SearchSynonyms { get; set; }

    /// <summary>off, counts or full; anything else keeps the store's mode.</summary>
    public string? AnalyticsMode { get; set; }

    public IList<bool> FilterChecks { get; } = [];

    public IList<bool> RangeChecks { get; } = [];

    public SettingsForm ToForm() => new(On, SortingValue, SearchSynonyms, [.. FilterChecks], [.. RangeChecks], AnalyticsMode);
}
