using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace OrangeFilters.Analytics.Reports;

/// <summary>One event of a session, as the "Посетители" screen reads it.</summary>
public sealed record PathEvent(string Name, int? CategoryId, string? Facet, string? Value, int? AfterCount, int? ProductId, JsonObject Props);

/// <summary>
/// The steps of a visitor's session in words (spec analytics-console, "Visitor paths screen"): what they chose, removed, how many
/// products were left, what they opened. Events that only repeat a step (zero_results after a filter, a leave after a product) are
/// not steps.
/// </summary>
public static class SessionPath
{
    public static string? Step(PathEvent e, Func<int, string?> categoryName)
    {
        ArgumentNullException.ThrowIfNull(e);
        ArgumentNullException.ThrowIfNull(categoryName);
        return e.Name switch
        {
            "list_view" => e.CategoryId is { } id ? categoryName(id) ?? $"Категория #{id}" : "Список товаров",
            "filter_apply" => $"{e.Facet}: {e.Value}{Left(e)}",
            "filter_remove" => $"снял {e.Facet}: {e.Value}{Left(e)}",
            "range_apply" => $"{e.Facet}: от {Num(e.Props["lo"])} до {Num(e.Props["hi"])}{Left(e)}",
            "range_remove" => $"снял {e.Facet}{Left(e)}",
            "filters_clear" => $"снял все фильтры{Left(e)}",
            "product_click" or "suggest_pick" => $"открыл товар #{e.ProductId}",
            "list_leave" => Bool(e.Props["clicked"]) ? null : "ушёл без перехода",
            "zero_results" => null,
            "search" => $"поиск «{e.Value}» ({Num(e.Props["results"])})",
            "keyword" => $"поиск в категории «{e.Value}»{Left(e)}",
            "sort_change" => $"сортировка: {Text(e.Props["to"])}",
            _ => e.Name,
        };
    }

    private static string Left(PathEvent e) => e.AfterCount is { } n ? $" ({n.ToString(CultureInfo.InvariantCulture)})" : "";

    private static string Num(JsonNode? node) =>
        node is JsonValue v && v.TryGetValue<double>(out var d) ? d.ToString("0.##", CultureInfo.InvariantCulture) : "?";

    private static string Text(JsonNode? node) => node is JsonValue v && v.TryGetValue<string>(out var s) ? s : "?";

    private static bool Bool(JsonNode? node) => node is JsonValue v && v.GetValueKind() == JsonValueKind.True;
}
