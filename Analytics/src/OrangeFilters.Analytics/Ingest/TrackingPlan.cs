using System.Collections.Frozen;
using System.Text.Json;

namespace OrangeFilters.Analytics.Ingest;

public enum FieldType { WholeNumber, Number, Text, Uuid, Enum, Bool, Array }

public sealed record FieldSpec(FieldType Type, int? Max, bool Required, bool Mask, IReadOnlySet<string>? Values);

/// <summary>
/// tracking-plan.json, the contract with the storefront client (design, decision 4): the schema version, the batch and common fields,
/// and each event's fields with their types and lengths. Embedded in the assembly from the same file the client is tested against.
/// </summary>
public sealed class TrackingPlan
{
    public required int SchemaVersion { get; init; }
    public required int MaxEvents { get; init; }
    public required int MaxBodyBytes { get; init; }
    public required FrozenDictionary<string, FieldSpec> Common { get; init; }
    public required FrozenDictionary<string, FrozenDictionary<string, FieldSpec>> Events { get; init; }

    public static TrackingPlan Load()
    {
        using var stream = typeof(TrackingPlan).Assembly.GetManifestResourceStream("tracking-plan.json")
            ?? throw new InvalidOperationException("tracking-plan.json is not embedded");
        using var doc = JsonDocument.Parse(stream);
        var root = doc.RootElement;
        var limits = root.GetProperty("limits");
        return new TrackingPlan
        {
            SchemaVersion = root.GetProperty("sv").GetInt32(),
            MaxEvents = limits.GetProperty("maxEvents").GetInt32(),
            MaxBodyBytes = limits.GetProperty("maxBodyBytes").GetInt32(),
            Common = Fields(root.GetProperty("common")),
            Events = root.GetProperty("events").EnumerateObject().ToFrozenDictionary(p => p.Name, p => Fields(p.Value), StringComparer.Ordinal),
        };
    }

    private static FrozenDictionary<string, FieldSpec> Fields(JsonElement group) =>
        group.EnumerateObject().ToFrozenDictionary(p => p.Name, p => Field(p.Value), StringComparer.Ordinal);

    private static FieldSpec Field(JsonElement f)
    {
        var type = f.GetProperty("type").GetString() switch
        {
            "int" => FieldType.WholeNumber,
            "number" => FieldType.Number,
            "string" => FieldType.Text,
            "uuid" => FieldType.Uuid,
            "enum" => FieldType.Enum,
            "bool" => FieldType.Bool,
            "array" => FieldType.Array,
            var other => throw new InvalidOperationException($"tracking-plan.json: unknown type {other}"),
        };
        return new FieldSpec(
            type,
            f.TryGetProperty("max", out var max) ? max.GetInt32() : null,
            f.TryGetProperty("required", out var req) && req.GetBoolean(),
            f.TryGetProperty("mask", out var mask) && mask.GetBoolean(),
            f.TryGetProperty("values", out var values) ? values.EnumerateArray().Select(v => v.GetString()!).ToFrozenSet(StringComparer.Ordinal) : null);
    }
}
