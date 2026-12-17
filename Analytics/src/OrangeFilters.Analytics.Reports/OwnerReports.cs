namespace OrangeFilters.Analytics.Reports;

/// <summary>A screen of the owner's tab and the period it covers.</summary>
public sealed record OwnerPage(Report Report, ReportPeriod Period);

/// <summary>
/// The screens of the store owner's Analytics tab (task 5.4, spec analytics-console "Owner analytics tab"). The tab names
/// its store only by the BigCommerce store hash of the app's session, never by an ID from the address, and gets only the
/// store screens; the console's screens over all stores and the visitor paths stay in the console.
/// </summary>
public sealed class OwnerReports(ReportQueries queries)
{
    public const string Overview = "overview";
    public const string Filters = "filters";
    public const string DeadEnds = "dead-ends";
    public const string Search = "search";

    public static readonly IReadOnlyList<string> Screens = [Overview, Filters, DeadEnds, Search];

    /// <summary>The period asked for, or the last 30 days up to today in the store's time zone, as the console opens.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The period is backwards or longer than a year, or only one end is given.</exception>
    public static ReportPeriod PeriodOf(DateOnly? from, DateOnly? to, TimeZoneInfo zone, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(zone);
        return (from, to) switch
        {
            ({ } f, { } t) => ReportPeriod.Create(f, t),
            (null, null) => ReportPeriod.Last(30, DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime)),
            _ => throw new ArgumentOutOfRangeException(nameof(to), "a period needs both ends"),
        };
    }

    /// <returns>The screen and its period, or null when the screen is not an owner screen or the analytics has no such store.</returns>
    /// <exception cref="ArgumentOutOfRangeException">See <see cref="PeriodOf"/>.</exception>
    public async Task<OwnerPage?> PageAsync(string storeHash, string screen, DateOnly? from, DateOnly? to, int? categoryId, DateTimeOffset now,
        CancellationToken ct = default)
    {
        if (!Screens.Contains(screen, StringComparer.Ordinal)
            || await queries.StoreIdByHashAsync(storeHash, ct).ConfigureAwait(false) is not { } id
            || await queries.StoreAsync(id, ct).ConfigureAwait(false) is not { } store)
        {
            return null;
        }

        var period = PeriodOf(from, to, store.Zone, now);
        Report? report = screen switch
        {
            Overview => await queries.OverviewAsync(id, period, ct).ConfigureAwait(false),
            Filters => await queries.FiltersAsync(id, period, categoryId, ct).ConfigureAwait(false),
            DeadEnds => await queries.DeadEndsAsync(id, period, ct).ConfigureAwait(false),
            _ => await queries.SearchAsync(id, period, ct).ConfigureAwait(false),
        };
        return report is null ? null : new OwnerPage(report, period);
    }
}
