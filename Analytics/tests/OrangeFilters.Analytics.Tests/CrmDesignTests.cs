using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrangeFilters.Analytics.Reports;
using OrangeFilters.Analytics.Reports.Components;
using Xunit;

namespace OrangeFilters.Analytics.Tests;

/// <summary>
/// The console's design pass (design, decision 35): status cells get a coloured badge with the same text, the summary gets a day
/// series and funnel shares for its charts, and the charts are SVG with no inline style. The tables themselves stay as the CSV has them.
/// </summary>
public sealed class CrmDesignTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly ReportPeriod Week = ReportPeriod.Create(new DateOnly(2027, 1, 4), new DateOnly(2027, 1, 10));

    // ---------- tones ----------

    [Theory]
    [InlineData("Этап", "работает", "good")]
    [InlineData("Этап", "настроил", "info")]
    [InlineData("Этап", "установил", "warn")]
    [InlineData("Этап", "затих", "warn")]
    [InlineData("Этап", "удалил", "muted")]
    [InlineData("Этап", "что-то новое", null)]
    [InlineData("Здоровье", "ок", "good")]
    [InlineData("Здоровье", "—", "good")]
    [InlineData("Здоровье", "проблема с токеном; не сохранил", "bad")]
    [InlineData("Риск ухода", "нет", "good")]
    [InlineData("Риск ухода", "владелец не заходит 30 дней", "bad")]
    [InlineData("Тренд", "+25%", "good")]
    [InlineData("Тренд", "новые", "good")]
    [InlineData("Тренд", "−40%", "bad")]
    [InlineData("Тренд к прошлой неделе", "-40%", "bad")]
    [InlineData("Тренд", "—", "muted")]
    [InlineData("Магазин", "работает", null)]
    public void A_status_cell_gets_its_tone_by_column(string header, string cell, string? tone) =>
        Assert.Equal(tone, CellTone.Of(header, cell));

    // ---------- the summary's charts ----------

    [Fact]
    public void Every_day_of_the_period_is_in_the_day_series_with_zeros_where_nothing_happened()
    {
        var report = Summary(byDay: [new DayTotal(new DateOnly(2027, 1, 5), 40, 7, 3), new DayTotal(new DateOnly(2027, 1, 9), 10, 1, 0)]);

        Assert.Equal(7, report.ByDay.Count);
        Assert.Equal(new DateOnly(2027, 1, 4), report.ByDay[0].Day);
        Assert.Equal(new DateOnly(2027, 1, 10), report.ByDay[^1].Day);
        Assert.Equal(new DayTotal(new DateOnly(2027, 1, 5), 40, 7, 3), report.ByDay[1]);
        Assert.Equal(new DayTotal(new DateOnly(2027, 1, 6), 0, 0, 0), report.ByDay[2]);
        Assert.Equal(50, report.ByDay.Sum(d => d.ListViews));
    }

    [Fact]
    public void The_funnel_steps_carry_their_share_of_all_installations()
    {
        var report = Summary(funnel:
        [
            Row(1, ClientStage.Live, first: new DateOnly(2027, 1, 2)),
            Row(2, ClientStage.Live, first: new DateOnly(2027, 1, 3)),
            Row(3, ClientStage.Configured),
            Row(4, ClientStage.Uninstalled, first: new DateOnly(2027, 1, 1)),
        ]);

        Assert.Equal(
        [
            ("Установили", 4, Cell.Share(4, 4)),
            ("Дошли до первого клика", 3, Cell.Share(3, 4)),
            ("Работают сейчас", 2, Cell.Share(2, 4)),
            ("Удалили", 1, Cell.Share(1, 4)),
            ("Под риском ухода", report.Funnel.Count(f => f.Risk(Now).Count > 0), Cell.Share(report.Funnel.Count(f => f.Risk(Now).Count > 0), 4)),
        ], report.FunnelSteps);
        Assert.Equal(["Установили", "4"], report.FunnelTable.Rows[0]);
    }

    [Fact]
    public void The_area_line_is_smooth_with_handles_halfway_and_never_above_its_points()
    {
        var path = AreaChart.Path([(0, 100), (100, 20), (200, 60)]);

        Assert.Equal("M 0 100 C 50 100 50 20 100 20 C 150 20 150 60 200 60", path);
    }

    // ---------- rendering ----------

    [Fact]
    public async Task Status_cells_render_as_badges_with_the_same_text_and_clients_link_to_their_cards()
    {
        var report = Summary(funnel: [Row(7, ClientStage.Live, first: new DateOnly(2027, 1, 2))],
            byDay: [new DayTotal(new DateOnly(2027, 1, 5), 40, 7, 3)]);

        var html = await RenderAsync<AllStoresScreen>(new()
        {
            ["Report"] = report,
            ["ClientHref"] = (Func<int, string>)(id => "/clients/" + id),
        });

        Assert.Contains("""<td><span class="of-badge" data-tone="good">работает</span></td>""", html, StringComparison.Ordinal);
        Assert.Contains("""<a class="of-row-link" href="/clients/7">a7.com</a>""", html, StringComparison.Ordinal);
        Assert.Contains("""data-report="all-totals" data-variant="tiles" """.TrimEnd(), html, StringComparison.Ordinal);
        Assert.Contains("""data-chart="views-by-day" """.TrimEnd(), html, StringComparison.Ordinal);
        Assert.DoesNotContain("style=", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_meter_is_as_wide_as_its_share_of_the_largest()
    {
        var html = await RenderAsync<MeterList>(new()
        {
            ["Id"] = "test",
            ["Items"] = (IReadOnlyList<MeterList.Item>)[new("Диваны", 120), new("Стулья", 30, "25%", CellTone.Bad)],
        });

        Assert.Contains("""class="of-meter-fill" width="100" """.TrimEnd(), html, StringComparison.Ordinal);
        Assert.Contains("""class="of-meter-fill" width="25" height="10" data-tone="bad" """.TrimEnd(), html, StringComparison.Ordinal);
        Assert.Contains("<small>25%</small>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_client_card_bars_its_largest_categories_and_keeps_the_whole_table_behind_a_summary()
    {
        var categories = Enumerable.Range(1, 10).Select(i => new CategorySize(i, "Категория " + i, i * 10)).ToList();
        var card = new ClientCardReport(Row(5, ClientStage.Live).Client, "hash5", [], extras: new ClientExtras(null, new CatalogSize(550, 10, Now), categories));

        var html = await RenderAsync<ClientCardScreen>(new() { ["Report"] = card, ["Contact"] = new StoreContact("owner@example.com") });

        Assert.Equal(8, CountOf(html, "class=\"of-meter-label\""));
        Assert.Contains(">Категория 10</span>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("of-meter-label\">Категория 1</span>", html, StringComparison.Ordinal);
        Assert.Contains("<summary>Все категории (10)</summary>", html, StringComparison.Ordinal);
        Assert.Contains("""data-report="client-catalog" """.TrimEnd(), html, StringComparison.Ordinal);
        Assert.Contains("""data-report="client-summary" data-variant="facts" """.TrimEnd(), html, StringComparison.Ordinal);
        Assert.Contains("mailto:owner@example.com", html, StringComparison.Ordinal);
    }

    // ---------- helpers ----------

    private static FunnelRow Row(int id, ClientStage stage, DateOnly? first = null)
    {
        var facts = new ClientFacts(new StoreSetupFacts(Now.AddDays(-20), stage == ClientStage.Uninstalled ? Now : null, true, 1, true, false, null), "counts",
            null, null, null, null, null);
        return new FunnelRow(new ClientRow(new StoreRef(id, $"a{id}.com", "counts", "UTC"), facts, stage, [], []), first, Now.AddDays(-1), null, null);
    }

    private static AllStoresReport Summary(IReadOnlyList<FunnelRow>? funnel = null, IReadOnlyList<DayTotal>? byDay = null) =>
        new(Week, Now, funnel ?? [], [], [], [], [], byDay);

    private static int CountOf(string text, string part) => (text.Length - text.Replace(part, "", StringComparison.Ordinal).Length) / part.Length;

    private static async Task<string> RenderAsync<T>(Dictionary<string, object?> parameters) where T : IComponent
    {
        var services = new ServiceCollection().AddLogging().BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>());
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
            (await renderer.RenderComponentAsync<T>(ParameterView.FromDictionary(parameters))).ToHtmlString());
        return System.Net.WebUtility.HtmlDecode(html);
    }
}
