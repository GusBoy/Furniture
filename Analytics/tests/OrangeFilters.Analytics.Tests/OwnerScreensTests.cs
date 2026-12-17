using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrangeFilters.Analytics.Reports;
using OrangeFilters.Analytics.Reports.Components;
using Xunit;

namespace OrangeFilters.Analytics.Tests;

/// <summary>
/// The store owner's Analytics tab (task 5.4) shows the console's screens in English: owners are BigCommerce merchants,
/// the console stays Russian for Gus. Every word of the owner screens has an English text.
/// </summary>
public sealed partial class OwnerScreensTests
{
    private static readonly StoreRef Store = new(1, "https://shop.example.com", "counts", "UTC");
    private static readonly ReportPeriod Period = ReportPeriod.Create(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 2));

    public static TheoryData<string> Screens => ["overview", "filters", "filters-empty", "dead-ends", "search", "search-empty", "overview-empty"];

    [Theory]
    [MemberData(nameof(Screens))]
    public async Task The_owner_screens_have_no_Russian_in_English(string screen)
    {
        var html = await RenderAsync(Sample(screen), ReportText.English);

        Assert.DoesNotMatch(Cyrillic(), html);
    }

    [Fact]
    public async Task The_english_overview_names_its_numbers()
    {
        var html = await RenderAsync(Sample("overview"), ReportText.English);

        Assert.Contains("<h1>Overview</h1>", html, StringComparison.Ordinal);
        Assert.Contains("List views", html, StringComparison.Ordinal);
        Assert.Contains("Dead ends (no products)", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_a_language_the_screens_stay_Russian_for_the_console()
    {
        var html = await RenderAsync(Sample("overview"), text: null);

        Assert.Contains("<h1>Обзор</h1>", html, StringComparison.Ordinal);
        Assert.Contains("Показы списков", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Store_data_is_never_translated()
    {
        Assert.Equal("Обзор-магазина", ReportText.English["Обзор-магазина"]);
        Assert.Equal("Overview", ReportText.English["Обзор"]);
        Assert.Equal("Обзор", ReportText.Russian["Обзор"]);
    }

    private static Report Sample(string screen) => screen switch
    {
        "overview" => new OverviewReport(Store, Period, [new OverviewDay(Period.From, 10, 4, 2, 1, 3, 5, 1)]),
        "overview-empty" => new OverviewReport(Store, Period, []),
        "filters" => new FiltersReport(Store, Period, null, [new CategoryRef(7, "Sofas")],
            [new FacetRow("Color", "Red", 5, 1, 0, 1, 2)], ["Material"]),
        "filters-empty" => new FiltersReport(Store, Period, new CategoryRef(7, "Sofas"), [], [], []),
        "dead-ends" => new DeadEndsReport(Store, Period, [new SelectionCount("Color: Red", 2)], []),
        "search" => new SearchReport(Store, Period, [new SearchRow("sofa", 3, 1, 0)]),
        "search-empty" => new SearchReport(Store, Period, []),
        _ => throw new ArgumentOutOfRangeException(nameof(screen)),
    };

    private static async Task<string> RenderAsync(Report report, ReportText? text)
    {
        var services = new ServiceCollection().AddLogging().BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>());
        var parameters = new Dictionary<string, object?>
        {
            ["Report"] = report,
            ["Text"] = text,
            ["CategoryHref"] = (Func<int?, string>)(c => "/analytics/filters?category=" + c),
        };
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
            (await renderer.RenderComponentAsync<OwnerScreen>(ParameterView.FromDictionary(parameters))).ToHtmlString());

        // The renderer writes non-ASCII letters as character references; decode them, or Russian would pass unseen.
        return System.Net.WebUtility.HtmlDecode(html);
    }

    [GeneratedRegex("[А-Яа-яЁё]")]
    private static partial Regex Cyrillic();
}

/// <summary>The period of the owner's tab (task 5.4): the console's default, counted in the store's time zone.</summary>
public sealed class OwnerPeriodTests
{
    private static readonly TimeZoneInfo NewYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    [Fact]
    public void Without_dates_the_tab_shows_the_last_30_days_in_the_store_zone()
    {
        // 03:00 UTC on Jan 11 is still Jan 10 in New York
        var period = OwnerReports.PeriodOf(null, null, NewYork, new DateTimeOffset(2027, 1, 11, 3, 0, 0, TimeSpan.Zero));

        Assert.Equal(new ReportPeriod(new DateOnly(2026, 12, 12), new DateOnly(2027, 1, 10)), period);
    }

    [Fact]
    public void Given_dates_are_used_as_they_are() =>
        Assert.Equal(new ReportPeriod(new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 5)),
            OwnerReports.PeriodOf(new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 5), NewYork, DateTimeOffset.UnixEpoch));

    [Theory]
    [InlineData("2027-01-05", "2027-01-01")]
    [InlineData("2025-01-01", "2027-01-01")]
    [InlineData("2027-01-01", null)]
    [InlineData(null, "2027-01-01")]
    public void A_bad_period_is_refused(string? from, string? to) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => OwnerReports.PeriodOf(Parse(from), Parse(to), NewYork, DateTimeOffset.UnixEpoch));

    private static DateOnly? Parse(string? text) => text is null ? null : DateOnly.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
}
