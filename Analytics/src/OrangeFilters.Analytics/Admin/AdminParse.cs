using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace OrangeFilters.Analytics.Admin;

/// <summary>What the admin knows of the store: its domain and its analytics settings. Upserted into analytics.store.</summary>
public sealed record AdminStoreInfo(string Domain, string? Key, string? Mode, double? Sample);

/// <summary>One admin event as FilterAppWeb sends it (design, decision 23).</summary>
public sealed record AdminRequest(string Name, string StoreHash, string? User, JsonObject Props, JsonObject? Before, JsonObject? After, AdminStoreInfo? Store);

public readonly record struct AdminParseResult(AdminRequest? Request, string? Error);

/// <summary>
/// Reads the body of POST /a. A wrong request is refused with a short reason (the caller is our own server and logs it); props outside
/// the plan of the event are dropped, so nothing else (an e-mail, say) can reach the database through them.
/// </summary>
public static partial class AdminParse
{
    public static readonly IReadOnlySet<string> Modes = new HashSet<string>(StringComparer.Ordinal) { "off", "counts", "full" };

    private static readonly Dictionary<string, Func<JsonObject, JsonObject>> Plan = new(StringComparer.Ordinal)
    {
        ["app_installed"] = _ => [],
        ["app_uninstalled"] = _ => [],
        ["app_opened"] = _ => [],
        ["settings_viewed"] = p => Keep(p, ("ready", v => v.GetValueKind() is JsonValueKind.True or JsonValueKind.False)),
        // the ingest works out what changed and the summary from the snapshots itself
        ["settings_saved"] = _ => [],
        ["settings_save_failed"] = p => Keep(p, ("reason", v => v.GetValueKind() == JsonValueKind.String && (string?)v is "synonyms" or "exception")),
        ["token_problem"] = p => Keep(p, ("reason", v => v.GetValueKind() == JsonValueKind.String && ((string?)v)?.Length <= 60)),
        ["analytics_mode_changed"] = p => Keep(p,
            ("from", v => v.GetValueKind() == JsonValueKind.String && Modes.Contains((string)v!)),
            ("to", v => v.GetValueKind() == JsonValueKind.String && Modes.Contains((string)v!)),
            ("by", v => v.GetValueKind() == JsonValueKind.String && (string?)v == "console")),
        ["settings_left_unsaved"] = _ => [],
    };

    public static IEnumerable<string> Names => Plan.Keys;

    public static AdminParseResult Parse(ReadOnlySpan<byte> body)
    {
        JsonObject root;
        try
        {
            if (JsonNode.Parse(body) is not JsonObject o) return Refuse("json");
            root = o;
        }
        catch (JsonException)
        {
            return Refuse("json");
        }

        if (Text(root["name"]) is not { } name || !Plan.TryGetValue(name, out var keep)) return Refuse("name");
        if (Text(root["store"]) is not { } store || !StoreHash().IsMatch(store)) return Refuse("store");
        var user = Text(root["user"]);
        if (root["user"] is not null && (user is null || user.Length is 0 or > 40)) return Refuse("user");

        var props = root["props"] is JsonObject p ? keep(p) : [];
        var before = root["before"] as JsonObject;
        var after = root["after"] as JsonObject;
        if (name == "settings_saved" && after is null) return Refuse("after");

        AdminStoreInfo? info = null;
        if (root["shop"] is JsonObject shop)
        {
            var mode = Text(shop["mode"])?.Trim().ToLowerInvariant();
            if (mode is not null && !Modes.Contains(mode)) return Refuse("mode");
            if (HostOf(Text(shop["domain"])) is not { } host) return Refuse("domain");
            var key = Text(shop["key"])?.Trim();
            if (key is { Length: 0 or > 40 }) key = null;
            double? sample = shop["sample"] is JsonValue sv && sv.TryGetValue<double>(out var d) && d is >= 0 and <= 1 ? d : null;
            info = new AdminStoreInfo(host, key, mode, sample);
        }

        return new AdminParseResult(new AdminRequest(name, store, user, props, before, after, info), null);
    }

    /// <summary>The host of a store domain as BigCommerce settings hold it ("https://shop.com/", "shop.com"), lower case; null if it is not one.</summary>
    public static string? HostOf(string? domain)
    {
        var text = domain?.Trim();
        if (string.IsNullOrEmpty(text)) return null;
        if (!text.Contains("://", StringComparison.Ordinal)) text = "https://" + text;
        return Uri.TryCreate(text, UriKind.Absolute, out var uri) && uri.HostNameType == UriHostNameType.Dns && uri.Host.Contains('.', StringComparison.Ordinal)
            ? uri.Host.ToLowerInvariant()
            : null;
    }

    private static AdminParseResult Refuse(string reason) => new(null, reason);

    private static string? Text(JsonNode? node) =>
        node is JsonValue v && v.GetValueKind() == JsonValueKind.String ? (string?)v : null;

    private static JsonObject Keep(JsonObject props, params (string Name, Func<JsonNode, bool> Valid)[] allowed)
    {
        var kept = new JsonObject();
        foreach (var (prop, valid) in allowed)
            if (props[prop] is { } value && valid(value)) kept[prop] = value.DeepClone();
        return kept;
    }

    // BigCommerce store hashes: short, lower-case letters and digits
    [GeneratedRegex("^[a-z0-9]{1,40}$")]
    private static partial Regex StoreHash();
}
