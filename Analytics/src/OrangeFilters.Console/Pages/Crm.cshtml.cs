using OrangeFilters.Analytics.Reports;

namespace OrangeFilters.ConsoleApp.Pages;

/// <summary>The CRM overview: clients by stage, the ones that need attention, the latest admin actions over all clients.</summary>
public sealed class CrmModel(ClientQueries clients, TimeProvider time) : ReportPage
{
    protected override async Task<Report?> LoadAsync(CancellationToken ct) => await clients.OverviewAsync(time.GetUtcNow(), ct).ConfigureAwait(false);
}
