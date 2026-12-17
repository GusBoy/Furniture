using OrangeFilters.Analytics.Reports;

namespace OrangeFilters.ConsoleApp.Pages;

/// <summary>"Все клиенты" (CRM, task 5.5): every store with its stage and health; the CSV has no e-mail.</summary>
public sealed class ClientsModel(ClientQueries clients, TimeProvider time) : ReportPage
{
    public static string ClientHref(int storeId) => FormattableString.Invariant($"/clients/{storeId}");

    protected override async Task<Report?> LoadAsync(CancellationToken ct) => await clients.ClientsAsync(time.GetUtcNow(), ct).ConfigureAwait(false);
}
