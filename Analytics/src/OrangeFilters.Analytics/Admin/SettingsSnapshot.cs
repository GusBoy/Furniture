using System.Text.Json;
using System.Text.Json.Nodes;

namespace OrangeFilters.Analytics.Admin;

/// <summary>
/// The store's settings.json as the admin saved it, for analytics.settings_history (design, decision 8). Credentials never stay in a
/// snapshot, whatever the admin sent.
/// </summary>
public static class SettingsSnapshot
{
    // a field whose name holds any of these is a credential or personal: StorefrontToken, TokenExpires, AccessToken, UserEmail, ...
    private static readonly string[] Forbidden = ["token", "secret", "password", "email", "mail"];

    /// <summary>A copy without credential fields, at any depth.</summary>
    public static JsonObject Clean(JsonObject settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return (JsonObject)CleanNode(settings)!;
    }

    /// <summary>Top-level fields that differ between the two snapshots (appeared, went or changed), in name order. No "before": all of "after".</summary>
    public static IReadOnlyList<string> Changed(JsonObject? before, JsonObject after)
    {
        ArgumentNullException.ThrowIfNull(after);
        var names = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var (name, value) in after)
            if (before is null || !before.TryGetPropertyValue(name, out var old) || !JsonNode.DeepEquals(old, value)) names.Add(name);
        if (before is not null)
            foreach (var (name, _) in before)
                if (!after.ContainsKey(name)) names.Add(name);
        return [.. names];
    }

    /// <summary>The props of settings_saved: filters on, number of hidden facets, ticked ranges, sorting, number of synonym groups.</summary>
    public static JsonObject Summary(JsonObject after)
    {
        ArgumentNullException.ThrowIfNull(after);
        var facets = after["FiltersViewModels"] as JsonArray ?? [];
        var ranges = after["RangesViewModels"] as JsonArray ?? [];
        var synonyms = Text(after["SearchSynonyms"]) ?? "";
        return new JsonObject
        {
            ["on"] = after["On"] is JsonValue on && on.GetValueKind() == JsonValueKind.True,
            ["hidden_facets"] = facets.OfType<JsonObject>().Count(f => !Ticked(f) && Text(f["Text"]) is { Length: > 0 }),
            ["ranges"] = new JsonArray([.. ranges.OfType<JsonObject>().Where(Ticked).Select(r => Text(r["Text"])?.Trim()).OfType<string>()
                .Where(t => t.Length > 0).Select(t => (JsonNode)t)]),
            ["sorting"] = Text(after["SortingValue"]),
            ["synonym_groups"] = synonyms.Split('\n').Count(line => !string.IsNullOrWhiteSpace(line)),
        };
    }

    private static JsonNode? CleanNode(JsonNode? node) => node switch
    {
        JsonObject o => new JsonObject(o.Where(p => !IsForbidden(p.Key)).Select(p => KeyValuePair.Create(p.Key, CleanNode(p.Value)))),
        JsonArray a => new JsonArray([.. a.Select(CleanNode)]),
        _ => node?.DeepClone(),
    };

    private static bool IsForbidden(string name) => Forbidden.Any(f => name.Contains(f, StringComparison.OrdinalIgnoreCase));

    private static bool Ticked(JsonObject item) => item["IsChecked"] is JsonValue v && v.GetValueKind() == JsonValueKind.True;

    private static string? Text(JsonNode? node) => node is JsonValue v && v.GetValueKind() == JsonValueKind.String ? (string?)v : null;
}
