using System.Text.Json;
using System.Text.Json.Nodes;
using OrangeFilters.Analytics.Ingest;
using OrangeFilters.Analytics.Stores;

namespace OrangeFilters.Analytics.Writing;

/// <summary>One row of analytics.event (design, decision 5).</summary>
public sealed class EventRow
{
    public required int StoreId { get; init; }
    public required DateTimeOffset ReceivedAt { get; init; }
    public DateTimeOffset? ClientAt { get; init; }
    public Guid? VisitorId { get; init; }
    public Guid? SessionId { get; init; }
    public required Guid PageViewId { get; init; }
    public required int Seq { get; init; }
    public required string Name { get; init; }
    public required short PageType { get; init; }
    public int? CategoryId { get; init; }
    public string? Facet { get; init; }
    public string? Value { get; init; }
    public int? AfterCount { get; init; }
    public int? ProductId { get; init; }
    public int? Position { get; init; }
    public required short Device { get; init; }
    public required string ClientVersion { get; init; }
    public required string Props { get; init; }
}

public static class EventRows
{
    private static readonly TimeSpan ClientClockSkew = TimeSpan.FromDays(7);
    /// <summary>Fields that have their own column; the rest of an event's fields go to props.</summary>
    private static readonly HashSet<string> Columns = new(StringComparer.Ordinal) { "f", "r", "val", "term", "after", "pid", "pos" };

    /// <summary>
    /// The rows of a batch. Visitor and session ids are kept only for a store in mode full (the client sends them only with
    /// consent); in mode counts they are dropped here whatever the client sent (design, decision 2).
    /// </summary>
    public static IEnumerable<EventRow> From(IngestBatch batch, StoreInfo store, Device device, DateTimeOffset receivedAt)
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(store);
        var keepIds = store.Mode == StoreMode.Full;
        foreach (var e in batch.Events)
        {
            var clientAt = DateTimeOffset.FromUnixTimeMilliseconds(Math.Clamp(e.ClientAtMs, 0, 253402300799999));
            var props = new JsonObject();
            foreach (var (k, v) in e.Fields)
                if (!Columns.Contains(k)) props[k] = v?.DeepClone();
            if (e.Build is not null) props["b"] = e.Build;
            yield return new EventRow
            {
                StoreId = store.StoreId,
                ReceivedAt = receivedAt,
                ClientAt = (clientAt - receivedAt).Duration() <= ClientClockSkew ? clientAt : null,
                VisitorId = keepIds ? batch.Visitor : null,
                SessionId = keepIds ? batch.Session : null,
                PageViewId = batch.PageView,
                Seq = e.Seq,
                Name = e.Name,
                PageType = (short)(e.PageType == "search" ? 2 : 1),
                CategoryId = e.CategoryId,
                Facet = Text(e, "f") ?? Text(e, "r"),
                Value = Text(e, "val") ?? Text(e, "term"),
                AfterCount = Number(e, "after"),
                ProductId = Number(e, "pid"),
                Position = Number(e, "pos"),
                Device = (short)device,
                ClientVersion = e.Version,
                Props = props.ToJsonString(JsonOptions),
            };
        }
    }

    private static readonly JsonSerializerOptions JsonOptions = new();

    private static string? Text(ClientEvent e, string field) => e.Fields.TryGetValue(field, out var v) && v is JsonValue s && s.TryGetValue<string>(out var t) ? t : null;

    private static int? Number(ClientEvent e, string field) =>
        e.Fields.TryGetValue(field, out var v) && BatchParser.AsLong(v) is >= int.MinValue and <= int.MaxValue and var n ? (int)n : null;
}
