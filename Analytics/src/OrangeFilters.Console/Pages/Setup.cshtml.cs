using OrangeFilters.Analytics.Reports;

namespace OrangeFilters.ConsoleApp.Pages;

public sealed class SetupModel(ReportQueries queries, TimeProvider time) : ReportPage
{
    protected override async Task<Report?> LoadAsync(CancellationToken ct) => await queries.SetupAsync(time.GetUtcNow(), ct).ConfigureAwait(false);
}
