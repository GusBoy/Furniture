using Microsoft.AspNetCore.Mvc;
using OrangeFilters.Analytics.Reports;

namespace OrangeFilters.ConsoleApp.Pages;

/// <summary>
/// One store's screens: <c>/stores/{id}/{screen}</c>, the period in <c>?from=…&amp;to=…</c> (by default the last 30 days in the
/// store's time zone). Gus sees every store; the store's own tab (task 5.4) will show these screens for its store alone.
/// </summary>
public sealed class StoreModel(ReportQueries queries, TimeProvider time) : ReportPage
{
    public static readonly IReadOnlyList<(string Screen, string Title)> Screens =
    [
        ("overview", "Обзор"), ("filters", "Фильтры"), ("dead-ends", "Тупики"), ("search", "Поиск"), ("visitors", "Посетители"),
        ("admin", "Действия в админке"),
    ];

    [FromRoute]
    public int Id { get; set; }

    [FromRoute]
    public string? Screen { get; set; }

    [FromQuery]
    public DateOnly? From { get; set; }

    [FromQuery]
    public DateOnly? To { get; set; }

    [FromQuery]
    public int? Category { get; set; }

    [FromQuery]
    public VisitorFilter Show { get; set; } = VisitorFilter.All;

    [FromQuery]
    public Guid? Session { get; set; }

    public StoreRef? Store { get; private set; }

    public ReportPeriod Period { get; private set; }

    public string ScreenName => Screen ?? "overview";

    protected override string ExportStore => Store?.Domain ?? "store";

    protected override ReportPeriod ExportPeriod => Period;

    protected override async Task<Report?> LoadAsync(CancellationToken ct)
    {
        Store = await queries.StoreAsync(Id, ct).ConfigureAwait(false);
        if (Store is null) return null;
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time.GetUtcNow(), Store.Zone).DateTime);
        Period = From is { } from && To is { } to ? ReportPeriod.Create(from, to) : ReportPeriod.Last(30, today);
        return ScreenName switch
        {
            "overview" => await queries.OverviewAsync(Id, Period, ct).ConfigureAwait(false),
            "filters" => await queries.FiltersAsync(Id, Period, Category, ct).ConfigureAwait(false),
            "dead-ends" => await queries.DeadEndsAsync(Id, Period, ct).ConfigureAwait(false),
            "search" => await queries.SearchAsync(Id, Period, ct).ConfigureAwait(false),
            "visitors" when Session is { } session => await queries.SessionAsync(Id, session, ct).ConfigureAwait(false),
            "visitors" => await queries.VisitorsAsync(Id, Period, Show, ct).ConfigureAwait(false),
            "admin" => await queries.StoreSetupAsync(Id, ct).ConfigureAwait(false),
            _ => null,
        };
    }

    public string Href(string screen, object? extra = null)
    {
        var query = new List<string> { $"from={Cell.Day(Period.From)}", $"to={Cell.Day(Period.To)}" };
        if (extra is not null) query.Add(extra.ToString()!);
        return $"/stores/{Id}/{screen}?{string.Join("&", query)}";
    }

    public string CategoryHref(int? category) => Href("filters", category is { } c ? $"category={c}" : null);

    public string FilterHref(VisitorFilter filter) => Href("visitors", $"show={filter}");

    public string SessionHref(Guid session) => Href("visitors", $"session={session}");
}
