using System.Text.Json;
using System.Text.Json.Nodes;

namespace OrangeFilters.Analytics.Reports;

/// <summary>How far a store got: installed, opened the app, saved settings, turned the filters on.</summary>
public enum SetupStage
{
    Installed,
    Opened,
    Saved,
    On,
}

/// <summary>
/// What the admin events say about one store's setup. <paramref name="FiltersOn"/> is "On" of the latest saved settings, null if it
/// never saved; <paramref name="NotReadySince"/> is when the app first showed "settings not ready" with no save since.
/// </summary>
public sealed record StoreSetupFacts(DateTimeOffset InstalledAt, DateTimeOffset? UninstalledAt, bool Opened, int Saves, bool? FiltersOn,
    bool LastSaveFailed, DateTimeOffset? NotReadySince)
{
    public SetupStage Stage => FiltersOn == true ? SetupStage.On : Saves > 0 ? SetupStage.Saved : Opened ? SetupStage.Opened : SetupStage.Installed;
}

/// <summary>Why a store is "stuck" on the "Настройка магазинов" screen (spec analytics-console, "Store setup screen").</summary>
public static class StuckReasons
{
    public static readonly TimeSpan Grace = TimeSpan.FromDays(1);

    public static IReadOnlyList<string> Of(StoreSetupFacts facts, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (facts.UninstalledAt is not null) return [];
        var reasons = new List<string>();
        var old = now - facts.InstalledAt > Grace;
        if (old && facts.Saves == 0) reasons.Add("нет сохранений");
        else if (old && facts.FiltersOn == false) reasons.Add("фильтры не включены");
        if (facts.LastSaveFailed) reasons.Add("последнее сохранение не удалось");
        if (facts.NotReadySince is { } since && now - since > Grace) reasons.Add("настройки не готовы");
        return reasons;
    }
}

/// <summary>
/// Facets the store shows (ticked in its latest saved settings) that nobody chose in the period: candidates to hide (design,
/// decision 25). Settings are kept per store, not per category, so in a category this lists the store's facets nobody chose there.
/// </summary>
public static class UnusedFacets
{
    public static IReadOnlyList<string> Of(JsonObject? settings, IEnumerable<string> applied)
    {
        ArgumentNullException.ThrowIfNull(applied);
        if (settings?["FiltersViewModels"] is not JsonArray facets) return [];
        var chosen = applied.Select(Key).ToHashSet(StringComparer.Ordinal);
        return [.. facets.OfType<JsonObject>()
            .Where(f => f["IsChecked"] is JsonValue v && v.GetValueKind() == JsonValueKind.True)
            .Select(f => f["Text"] is JsonValue t && t.TryGetValue<string>(out var s) ? s.Trim() : "")
            .Where(name => name.Length > 0 && !chosen.Contains(Key(name)))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.Ordinal)];
    }

    private static string Key(string name) => name.Trim().ToUpperInvariant();
}
