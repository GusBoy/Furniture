using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OrangeFilters.Analytics.Reports;

namespace OrangeFilters.ConsoleApp.Pages;

/// <summary>
/// A page that shows one report and exports its tables: <c>?handler=csv&amp;table=…</c> answers the same table as CSV, built from the
/// same report object the page shows, so the file and the screen cannot differ.
/// </summary>
public abstract class ReportPage : PageModel
{
    public Report? Report { get; protected set; }

    protected virtual string ExportStore => "all";

    protected virtual ReportPeriod ExportPeriod => default;

    protected abstract Task<Report?> LoadAsync(CancellationToken ct);

    /// <summary>The address of a table's CSV: this page with its own query, plus the handler and the table.</summary>
    public string CsvHref(string table)
    {
        var query = Request.Query.Where(q => q.Key is not ("handler" or "table"))
            .Select(q => $"{Uri.EscapeDataString(q.Key)}={Uri.EscapeDataString(q.Value.ToString())}");
        return Request.Path + "?" + string.Join("&", query.Append("handler=csv").Append("table=" + Uri.EscapeDataString(table)));
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        Report = await LoadOrNullAsync(ct).ConfigureAwait(false);
        return Report is null ? NotFound() : Page();
    }

    public async Task<IActionResult> OnGetCsvAsync(string? table, CancellationToken ct)
    {
        var report = await LoadOrNullAsync(ct).ConfigureAwait(false);
        var found = table is null ? null : report?.Table(table);
        if (found is null) return NotFound();
        var period = ExportPeriod == default ? ReportPeriod.Last(1, DateOnly.FromDateTime(DateTime.UtcNow)) : ExportPeriod;
        return File(ReportCsv.ToUtf8(found), "text/csv; charset=utf-8", ReportCsv.FileName(found.Id, ExportStore, period));
    }

    private async Task<Report?> LoadOrNullAsync(CancellationToken ct)
    {
        try
        {
            return await LoadAsync(ct).ConfigureAwait(false);
        }
        catch (ArgumentException)
        {
            return null; // a period backwards or longer than a year, typed into the address
        }
    }
}
