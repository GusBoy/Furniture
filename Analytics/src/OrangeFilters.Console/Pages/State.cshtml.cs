using OrangeFilters.Analytics.Reports;

namespace OrangeFilters.ConsoleApp.Pages;

public sealed class StateModel(ReportQueries queries, TimeProvider time) : ReportPage
{
    protected override async Task<Report?> LoadAsync(CancellationToken ct) => await queries.HealthAsync(time.GetUtcNow(), ct).ConfigureAwait(false);
}
