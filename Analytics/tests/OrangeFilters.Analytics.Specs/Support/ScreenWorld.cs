using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using OrangeFilters.Analytics.Reports;
using OrangeFilters.Analytics.Reports.Components;
using Xunit;

namespace OrangeFilters.Analytics.Specs.Support;

/// <summary>
/// The panel's screens as Gus sees them (task 5.1): the data read by ReportQueries under the reader's own login of_read, then the
/// screen's Razor component rendered to HTML, which the Then steps read like a browser would. The console's sign-in and pages
/// come in task 5.2; what they show is these components.
/// </summary>
public sealed class ScreenWorld : IAsyncDisposable
{
    private NpgsqlDataSource? _source;

    public NpgsqlDataSource Source => _source ??= NpgsqlDataSource.Create(Database.As("of_read"));

    public ReportQueries Queries => new(Source);

    /// <summary>The page shown last.</summary>
    public IDocument Page { get; private set; } = default!;

    /// <summary>The data of the page shown last.</summary>
    public Report? Shown { get; private set; }

    public async Task ShowAsync<TScreen>(Report? report, IReadOnlyDictionary<string, object?>? more = null) where TScreen : IComponent
    {
        Assert.NotNull(report);
        var parameters = new Dictionary<string, object?> { ["Report"] = report };
        foreach (var (name, value) in more ?? new Dictionary<string, object?>()) parameters[name] = value;
        await RenderAsync<TScreen>(report, parameters);
    }

    /// <summary>What the store owner's tab shows (task 5.4): its screen in English, or nothing.</summary>
    public async Task ShowOwnerAsync(Report? report)
    {
        if (report is null)
        {
            Shown = null;
            Page = await new HtmlParser().ParseDocumentAsync("");
            return;
        }

        await RenderAsync<OwnerScreen>(report, new Dictionary<string, object?> { ["Report"] = report, ["Text"] = ReportText.English });
    }

    private async Task RenderAsync<TScreen>(Report report, Dictionary<string, object?> parameters) where TScreen : IComponent
    {
        Shown = report;
        var services = new ServiceCollection().AddLogging().BuildServiceProvider();
        await using (services)
        await using (var renderer = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>()))
        {
            var html = await renderer.Dispatcher.InvokeAsync(async () =>
                (await renderer.RenderComponentAsync<TScreen>(ParameterView.FromDictionary(parameters))).ToHtmlString());
            Page = await new HtmlParser().ParseDocumentAsync(html);
        }
    }

    /// <summary>A table of the page by its data-report ID: headers, then rows of cell texts.</summary>
    public (List<string> Headers, List<List<string>> Rows) Table(string id)
    {
        var table = Page.QuerySelector($"table[data-report='{id}']");
        Assert.True(table is not null, $"the page has no table {id}");
        return ([.. table.QuerySelectorAll("thead th").Select(th => th.TextContent)],
            [.. table.QuerySelectorAll("tbody tr").Select(tr => tr.QuerySelectorAll("td").Select(td => td.TextContent).ToList())]);
    }

    /// <summary>The cells of the table's rows whose cells start with <paramref name="key"/>, by header.</summary>
    public Dictionary<string, string> Row(string id, params string[] key)
    {
        var (headers, rows) = Table(id);
        var row = rows.SingleOrDefault(r => r.Take(key.Length).SequenceEqual(key));
        Assert.True(row is not null, $"no row {string.Join(" | ", key)} in {id}: {string.Join("; ", rows.Select(r => string.Join(" | ", r)))}");
        return headers.Zip(row).ToDictionary(p => p.First, p => p.Second, StringComparer.Ordinal);
    }

    public async ValueTask DisposeAsync()
    {
        if (_source is not null) await _source.DisposeAsync();
        _source = null;
    }
}
