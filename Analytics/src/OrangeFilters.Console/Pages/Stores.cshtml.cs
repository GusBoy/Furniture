using OrangeFilters.Analytics.Reports;

namespace OrangeFilters.ConsoleApp.Pages;

public sealed class StoresModel(ReportQueries queries, TimeProvider time) : ReportPage
{
    public StoresReport Stores => (StoresReport)Report!;

    protected override async Task<Report?> LoadAsync(CancellationToken ct) =>
        await queries.StoresStatusAsync(time.GetUtcNow(), ct).ConfigureAwait(false);
}
