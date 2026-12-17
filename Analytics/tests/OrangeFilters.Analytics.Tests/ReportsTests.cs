using System.Text;
using System.Text.Json.Nodes;
using OrangeFilters.Analytics.Reports;
using Xunit;

namespace OrangeFilters.Analytics.Tests;

/// <summary>The parts of the panel's screens that need no database (design, decisions 9 and 25).</summary>
public sealed class ReportTableTests
{
    [Fact]
    public void A_row_must_have_a_cell_for_every_header() =>
        Assert.Throws<ArgumentException>(() => new ReportTable("t", ["a", "b"], [["1"]]));

    [Fact]
    public void Csv_has_the_headers_then_the_rows_with_crlf()
    {
        var t = new ReportTable("t", ["Фасет", "Выборов"], [["Color", "3"], ["Material", "1"]]);
        Assert.Equal("Фасет,Выборов\r\nColor,3\r\nMaterial,1\r\n", ReportCsv.Write(t));
    }

    [Theory]
    [InlineData("a,b", "\"a,b\"")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [InlineData("two\nlines", "\"two\nlines\"")]
    [InlineData("Color=Grey|Material=Glass", "Color=Grey|Material=Glass")]
    public void Csv_quotes_a_cell_only_when_it_must(string cell, string written) =>
        Assert.Equal($"h\r\n{written}\r\n", ReportCsv.Write(new ReportTable("t", ["h"], [[cell]])));

    [Theory]
    [InlineData("=HYPERLINK(1)")]
    [InlineData("+1+2")]
    [InlineData("@SUM(A1)")]
    [InlineData("-cmd")]
    [InlineData("\tx")]
    public void Csv_guards_a_cell_a_spreadsheet_would_run_as_a_formula(string cell) =>
        Assert.StartsWith("h\r\n'", ReportCsv.Write(new ReportTable("t", ["h"], [[cell]])), StringComparison.Ordinal);

    [Theory]
    [InlineData("-5")]
    [InlineData("-0.5")]
    public void Csv_leaves_a_negative_number_as_it_is(string cell) =>
        Assert.Equal($"h\r\n{cell}\r\n", ReportCsv.Write(new ReportTable("t", ["h"], [[cell]])));

    [Fact]
    public void Csv_bytes_start_with_a_bom_so_spreadsheets_read_utf8()
    {
        var bytes = ReportCsv.ToUtf8(new ReportTable("t", ["Фасет"], []));
        Assert.Equal([0xEF, 0xBB, 0xBF], bytes[..3]);
        Assert.Equal("Фасет\r\n", Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3));
    }

    [Fact]
    public void Csv_file_name_has_the_screen_store_and_period_and_nothing_else()
    {
        var name = ReportCsv.FileName("filters", "my shop/../x", new ReportPeriod(new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 30)));
        Assert.Equal("filters-my-shop-x-2027-01-01-2027-01-30.csv", name);
    }
}

public sealed class ReportPeriodTests
{
    [Fact]
    public void Last_days_end_today_and_include_it()
    {
        var p = ReportPeriod.Last(30, new DateOnly(2027, 1, 30));
        Assert.Equal((new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 30), 30), (p.From, p.To, p.Days));
    }

    [Theory]
    [InlineData("2027-01-10", "2027-01-09")]
    [InlineData("2026-01-01", "2027-01-10")]
    public void A_period_backwards_or_longer_than_a_year_is_refused(string from, string to) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ReportPeriod.Create(DateOnly.Parse(from, System.Globalization.CultureInfo.InvariantCulture),
            DateOnly.Parse(to, System.Globalization.CultureInfo.InvariantCulture)));
}

public sealed class SessionPathTests
{
    private static string? Step(string name, int? category = null, string? facet = null, string? value = null, int? after = null,
        int? pid = null, string props = "{}") =>
        SessionPath.Step(new PathEvent(name, category, facet, value, after, pid, (JsonObject)JsonNode.Parse(props)!),
            id => id == 10 ? "Living Room" : null);

    [Fact]
    public void A_list_is_named_by_its_category() => Assert.Equal("Living Room", Step("list_view", category: 10));

    [Fact]
    public void A_category_without_a_known_name_shows_its_number() => Assert.Equal("Категория #12", Step("list_view", category: 12));

    [Fact]
    public void A_list_without_a_category_is_a_list() => Assert.Equal("Список товаров", Step("list_view"));

    [Fact]
    public void A_filter_shows_what_was_left() => Assert.Equal("Color: Grey (34)", Step("filter_apply", facet: "Color", value: "Grey", after: 34));

    [Fact]
    public void A_removal_says_so() => Assert.Equal("снял Material: Glass (34)", Step("filter_remove", facet: "Material", value: "Glass", after: 34));

    [Fact]
    public void A_range_shows_its_bounds() =>
        Assert.Equal("Price: от 100 до 250 (12)", Step("range_apply", facet: "Price", after: 12, props: """{"lo":100,"hi":250}"""));

    [Fact]
    public void A_product_is_shown_by_its_number() => Assert.Equal("открыл товар #5", Step("product_click", pid: 5));

    [Fact]
    public void Leaving_without_a_product_is_a_step() => Assert.Equal("ушёл без перехода", Step("list_leave", props: """{"clicked":false}"""));

    [Fact]
    public void Leaving_after_a_product_is_not_a_step() => Assert.Null(Step("list_leave", props: """{"clicked":true}"""));

    [Fact]
    public void A_zero_result_is_already_in_the_filter_step() => Assert.Null(Step("zero_results"));

    [Fact]
    public void A_search_shows_the_term_and_results() => Assert.Equal("поиск «sofa» (0)", Step("search", value: "sofa", props: """{"results":0}"""));

    [Fact]
    public void A_sort_shows_the_new_order() => Assert.Equal("сортировка: price_asc", Step("sort_change", props: """{"from":"featured","to":"price_asc"}"""));

    [Fact]
    public void Clearing_shows_what_was_left() => Assert.Equal("снял все фильтры (120)", Step("filters_clear", after: 120));

    [Fact]
    public void Another_event_shows_its_name() => Assert.Equal("page_change", Step("page_change"));
}

public sealed class StuckReasonsTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 12, 0, 0, TimeSpan.Zero);

    private static StoreSetupFacts Facts(double installedDaysAgo, int saves = 0, bool? on = null, bool lastSaveFailed = false,
        double? notReadyDaysAgo = null, bool uninstalled = false) =>
        new(Now.AddDays(-installedDaysAgo), uninstalled ? Now.AddHours(-1) : null, Opened: true, saves, on, lastSaveFailed,
            notReadyDaysAgo is { } d ? Now.AddDays(-d) : null);

    [Fact]
    public void Installed_days_ago_and_never_saved() => Assert.Equal(["нет сохранений"], StuckReasons.Of(Facts(3), Now));

    [Fact]
    public void A_new_install_is_not_stuck_yet() => Assert.Empty(StuckReasons.Of(Facts(0.5), Now));

    [Fact]
    public void Saved_but_filters_off() => Assert.Equal(["фильтры не включены"], StuckReasons.Of(Facts(3, saves: 2, on: false), Now));

    [Fact]
    public void Saved_with_filters_on_is_fine() => Assert.Empty(StuckReasons.Of(Facts(3, saves: 2, on: true), Now));

    [Fact]
    public void The_last_save_failed_counts_at_once() =>
        Assert.Equal(["последнее сохранение не удалось"], StuckReasons.Of(Facts(0.1, saves: 1, on: true, lastSaveFailed: true), Now));

    [Fact]
    public void Settings_not_ready_for_over_a_day() =>
        Assert.Equal(["нет сохранений", "настройки не готовы"], StuckReasons.Of(Facts(3, notReadyDaysAgo: 2), Now));

    [Fact]
    public void An_uninstalled_store_is_not_stuck() => Assert.Empty(StuckReasons.Of(Facts(3, uninstalled: true), Now));

    [Theory]
    [InlineData(0, null, SetupStage.Opened)]
    [InlineData(1, false, SetupStage.Saved)]
    [InlineData(1, true, SetupStage.On)]
    public void The_funnel_stage_is_the_furthest_step(int saves, bool? on, SetupStage stage) =>
        Assert.Equal(stage, Facts(3, saves, on).Stage);

    [Fact]
    public void A_store_never_opened_is_only_installed() =>
        Assert.Equal(SetupStage.Installed, (Facts(3) with { Opened = false }).Stage);

    [Fact]
    public void A_store_opened_but_not_saved_is_opened() => Assert.Equal(SetupStage.Opened, Facts(3).Stage);
}

public sealed class UnusedFacetsTests
{
    private static JsonObject Settings(params (string Text, bool Ticked)[] facets) => new()
    {
        ["FiltersViewModels"] = new JsonArray([.. facets.Select(f => (JsonNode)new JsonObject { ["Text"] = f.Text, ["IsChecked"] = f.Ticked })]),
    };

    [Fact]
    public void A_ticked_facet_nobody_chose_is_unused() =>
        Assert.Equal(["Weight"], UnusedFacets.Of(Settings(("Color", true), ("Weight", true)), ["Color"]));

    [Fact]
    public void An_unticked_facet_is_already_hidden() =>
        Assert.Empty(UnusedFacets.Of(Settings(("Color", true), ("Weight", false)), ["Color"]));

    [Fact]
    public void Names_match_without_case_and_spaces() =>
        Assert.Empty(UnusedFacets.Of(Settings((" color ", true)), ["Color"]));

    [Fact]
    public void No_settings_no_list() => Assert.Empty(UnusedFacets.Of(null, []));

    [Fact]
    public void The_list_is_in_name_order() =>
        Assert.Equal(["Size", "Weight"], UnusedFacets.Of(Settings(("Weight", true), ("Size", true)), []));
}
