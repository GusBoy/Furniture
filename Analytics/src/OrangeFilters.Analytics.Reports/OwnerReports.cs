namespace OrangeFilters.Analytics.Reports;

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

    /// <returns>The screen's data, or null when the screen is not an owner screen or the analytics has no such store.</returns>
    public async Task<Report?> ReportAsync(string storeHash, string screen, ReportPeriod period, int? categoryId, CancellationToken ct = default)
    {
        if (!Screens.Contains(screen, StringComparer.Ordinal)
            || await queries.StoreIdByHashAsync(storeHash, ct).ConfigureAwait(false) is not { } store)
        {
            return null;
        }

        return screen switch
        {
            Overview => await queries.OverviewAsync(store, period, ct).ConfigureAwait(false),
            Filters => await queries.FiltersAsync(store, period, categoryId, ct).ConfigureAwait(false),
            DeadEnds => await queries.DeadEndsAsync(store, period, ct).ConfigureAwait(false),
            _ => await queries.SearchAsync(store, period, ct).ConfigureAwait(false),
        };
    }
}
