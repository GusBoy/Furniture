using Microsoft.AspNetCore.Mvc;
using OrangeFilters.Analytics.Reports;

namespace OrangeFilters.ConsoleApp.Pages;

/// <summary>
/// The CRM summary over all stores (task 5.7): the funnel of every client now, and the activity of all stores in the period from
/// <c>?from=…&amp;to=…</c> (by default the last 30 UTC days: the stores are in different time zones).
/// </summary>
public sealed class SummaryModel(ClientQueries clients, TimeProvider time) : ReportPage
{
    [FromQuery]
    public DateOnly? From { get; set; }

    [FromQuery]
    public DateOnly? To { get; set; }

    public ReportPeriod Period { get; private set; }

    protected override ReportPeriod ExportPeriod => Period;

    protected override async Task<Report?> LoadAsync(CancellationToken ct)
    {
        var now = time.GetUtcNow();
        Period = From is { } from && To is { } to ? ReportPeriod.Create(from, to) : ReportPeriod.Last(30, DateOnly.FromDateTime(now.UtcDateTime));
        return await clients.SummaryAsync(Period, now, ct).ConfigureAwait(false);
    }
}
