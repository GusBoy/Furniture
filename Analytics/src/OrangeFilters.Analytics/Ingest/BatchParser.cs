using System.Text.Json;
using System.Text.Json.Nodes;

namespace OrangeFilters.Analytics.Ingest;

public sealed record ClientEvent(
    string Name, long ClientAtMs, int Seq, string PageType, int? CategoryId, string Version, string? Build,
    IReadOnlyDictionary<string, JsonNode?> Fields);

public sealed record IngestBatch(string Key, Guid PageView, Guid BatchId, Guid? Visitor, Guid? Session, IReadOnlyList<ClientEvent> Events);

public sealed record ParseResult(IngestBatch? Batch, string? Reason)
{
    public bool Accepted => Batch is not null;
    public static ParseResult Drop(string reason) => new(null, reason);
}

/// <summary>
/// Reads one batch against tracking-plan.json (design, decisions 4 and 6). The whole batch is dropped when it is too big, has too
/// many events, another schema version or no key, page view or batch id. Inside a good batch an event with an unknown name or
/// without a required field is dropped alone; unknown fields and fields of the wrong type are dropped, strings are cut to the plan's
/// length, search text is masked again.
/// </summary>
public sealed class BatchParser(TrackingPlan plan)
{
    private static readonly JsonDocumentOptions DocumentOptions = new() { MaxDepth = 8 };

    public ParseResult Parse(ReadOnlySpan<byte> body)
    {
        if (body.Length > plan.MaxBodyBytes) return ParseResult.Drop("too big");
        JsonNode? root;
        try { root = JsonNode.Parse(body, documentOptions: DocumentOptions); }
        catch (JsonException) { return ParseResult.Drop("not json"); }
        if (root is not JsonObject batch) return ParseResult.Drop("not an object");

        if (Int(batch["sv"]) != plan.SchemaVersion) return ParseResult.Drop("schema version");
        var key = Str(batch["k"]);
        if (string.IsNullOrWhiteSpace(key) || key.Length > 40) return ParseResult.Drop("key");
        if (Uuid(batch["pv"]) is not { } pageView) return ParseResult.Drop("page view");
        if (Uuid(batch["bid"]) is not { } batchId) return ParseResult.Drop("batch id");
        if (batch["e"] is not JsonArray events || events.Count == 0) return ParseResult.Drop("no events");
        if (events.Count > plan.MaxEvents) return ParseResult.Drop("too many events");

        var read = new List<ClientEvent>(events.Count);
        foreach (var node in events)
            if (node is JsonObject e && ReadEvent(e) is { } ok) read.Add(ok);

        return new ParseResult(new IngestBatch(key, pageView, batchId, Uuid(batch["vid"]), Uuid(batch["sid"]), read), null);
    }

    private ClientEvent? ReadEvent(JsonObject e)
    {
        if (Str(e["n"]) is not { } name || !plan.Events.TryGetValue(name, out var fields)) return null;
        var common = new Dictionary<string, JsonNode?>(StringComparer.Ordinal);
        foreach (var (field, spec) in plan.Common)
        {
            var value = Clean(e[field], spec);
            if (value is null && spec.Required) return null;
            common[field] = value;
        }

        var own = new Dictionary<string, JsonNode?>(StringComparer.Ordinal);
        foreach (var (field, spec) in fields)
            if (Clean(e[field], spec) is { } value) own[field] = value;

        var seq = AsLong(common["q"]);
        if (seq is not (>= 0L and <= int.MaxValue)) return null;
        var cat = AsLong(common["cat"]);
        int? category = cat is >= 0L and <= int.MaxValue ? (int)cat.Value : null;
        return new ClientEvent(
            name,
            AsLong(common["t"]) ?? 0,
            (int)seq.Value,
            common["pt"]!.GetValue<string>(),
            category,
            common["v"]!.GetValue<string>(),
            common["b"]?.GetValue<string>(),
            own);
    }

    /// <summary>The value if it has the planned type (strings cut, search text masked); null otherwise.</summary>
    private static JsonValue? Clean(JsonNode? node, FieldSpec spec)
    {
        if (node is not JsonValue value) return null;
        switch (spec.Type)
        {
            case FieldType.WholeNumber:
                // whole numbers: int when it fits (most fields), long otherwise (the client time t, in ms)
                if (value.TryGetValue<long>(out var l)) return l is >= int.MinValue and <= int.MaxValue ? JsonValue.Create((int)l) : JsonValue.Create(l);
                if (value.TryGetValue<double>(out var d) && d == Math.Floor(d) && Math.Abs(d) < 9e15)
                    return d is >= int.MinValue and <= int.MaxValue ? JsonValue.Create((int)d) : JsonValue.Create((long)d);
                return null;
            case FieldType.Number:
                return value.TryGetValue<double>(out var n) && double.IsFinite(n) ? JsonValue.Create(n) : null;
            case FieldType.Bool:
                return value.TryGetValue<bool>(out var b) ? JsonValue.Create(b) : null;
            case FieldType.Enum:
                return value.TryGetValue<string>(out var s) && spec.Values!.Contains(s) ? JsonValue.Create(s) : null;
            case FieldType.Text:
                if (!value.TryGetValue<string>(out var text)) return null;
                var max = spec.Max ?? 200;
                text = spec.Mask ? Masking.MaskTerm(text, max) : (text.Length > max ? text[..max] : text);
                return JsonValue.Create(text);
            default:
                return null;
        }
    }

    internal static long? AsLong(JsonNode? node) => node is JsonValue v
        ? (v.TryGetValue<int>(out var i) ? i : v.TryGetValue<long>(out var l) ? l : null)
        : null;

    private static int? Int(JsonNode? node) => node is JsonValue v && v.TryGetValue<int>(out var i) ? i : null;
    private static string? Str(JsonNode? node) => node is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
    private static Guid? Uuid(JsonNode? node) => Str(node) is { } s && s.Length == 36 && Guid.TryParse(s, out var g) ? g : null;
}
