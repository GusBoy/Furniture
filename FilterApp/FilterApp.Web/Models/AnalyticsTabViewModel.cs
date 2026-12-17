using OrangeFilters.Analytics.Reports;

namespace FilterApp.Web.Models;

/// <summary>The owner's Analytics tab: the screen shown, its data if any, or a message instead.</summary>
public sealed record AnalyticsTabViewModel(string Screen, OwnerPage? Page, string? Message)
{
    public static readonly IReadOnlyList<(string Screen, string Title)> Tabs =
    [
        (OwnerReports.Overview, "Overview"), (OwnerReports.Filters, "Filters"), (OwnerReports.DeadEnds, "Dead ends"), (OwnerReports.Search, "Search"),
    ];

    /// <summary>A screen of the tab over the same period; never a store in the address.</summary>
    public string Href(string screen, int? category = null)
    {
        var path = "/analytics/" + screen;
        if (Page is null) return path;
        var query = $"?from={Cell.Day(Page.Period.From)}&to={Cell.Day(Page.Period.To)}";
        return category is { } c ? $"{path}{query}&category={c}" : path + query;
    }
}
