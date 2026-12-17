using OrangeFilters.Analytics.Reports;
using Xunit;

namespace OrangeFilters.Analytics.Tests;

public sealed class ClientFactsTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 12, 0, 0, TimeSpan.Zero);

    private static ClientFacts Client(bool? filtersOn = null, int saves = 0, DateTimeOffset? uninstalled = null, string mode = "counts",
        DateTimeOffset? lastEvent = null, DateTimeOffset? lastSaved = null, DateTimeOffset? token = null, DateTimeOffset? failed = null,
        DateTimeOffset? installed = null) =>
        new(new StoreSetupFacts(installed ?? Now.AddHours(-2), uninstalled, true, saves, filtersOn, false, null), mode, lastEvent, lastSaved,
            null, token, failed);

    [Fact]
    public void Stage_follows_the_events()
    {
        Assert.Equal(ClientStage.Installed, Client().StageAt(Now));
        Assert.Equal(ClientStage.Installed, Client(filtersOn: false, saves: 1).StageAt(Now));
        Assert.Equal(ClientStage.Configured, Client(filtersOn: true, saves: 1).StageAt(Now));
        Assert.Equal(ClientStage.Live, Client(filtersOn: true, saves: 1, lastEvent: Now.AddDays(-6.9)).StageAt(Now));
        Assert.Equal(ClientStage.Quiet, Client(filtersOn: true, saves: 1, lastEvent: Now.AddDays(-7)).StageAt(Now));
        Assert.Equal(ClientStage.Uninstalled, Client(filtersOn: true, lastEvent: Now.AddHours(-1), uninstalled: Now.AddMinutes(-1)).StageAt(Now));
    }

    [Theory]
    [InlineData(5, 4, "+25%")]
    [InlineData(3, 5, "−40%")]
    [InlineData(4, 4, "0%")]
    [InlineData(2, 0, "новые")]
    [InlineData(0, 0, "—")]
    public void Trend_compares_this_week_with_the_week_before(long now, long before, string trend) =>
        Assert.Equal(trend, (Client() with { Events7 = now, EventsPrev7 = before }).Trend);

    [Fact]
    public void Stage_names_are_russian()
    {
        Assert.Equal(["установил", "настроил", "работает", "затих", "удалил"], Enum.GetValues<ClientStage>().Select(ClientFacts.StageName));
    }

    [Fact]
    public void A_live_store_without_events_for_over_a_day_is_flagged_unless_its_mode_is_off()
    {
        Assert.Contains("нет событий больше суток", Client(true, 1, lastEvent: Now.AddDays(-2)).Health(Now));
        Assert.DoesNotContain("нет событий больше суток", Client(true, 1, lastEvent: Now.AddHours(-23)).Health(Now));
        Assert.DoesNotContain("нет событий больше суток", Client(true, 1, lastEvent: Now.AddDays(-2), mode: "off").Health(Now));
    }

    [Fact]
    public void A_configured_store_counts_silence_from_its_last_save_and_an_unconfigured_one_is_not_silent()
    {
        Assert.Contains("нет событий больше суток", Client(true, 1, lastSaved: Now.AddDays(-2)).Health(Now));
        Assert.DoesNotContain("нет событий больше суток", Client(true, 1, lastSaved: Now.AddHours(-3)).Health(Now));
        Assert.DoesNotContain("нет событий больше суток", Client(installed: Now.AddDays(-3)).Health(Now));
    }

    [Fact]
    public void Token_problems_and_save_errors_count_for_a_week()
    {
        Assert.Contains("проблема с токеном", Client(token: Now.AddDays(-6)).Health(Now));
        Assert.DoesNotContain("проблема с токеном", Client(token: Now.AddDays(-8)).Health(Now));
        Assert.Contains("ошибка сохранения", Client(failed: Now.AddDays(-1)).Health(Now));
        Assert.DoesNotContain("ошибка сохранения", Client(failed: Now.AddDays(-7)).Health(Now));
    }

    [Fact]
    public void Stuck_reasons_join_the_health_and_an_uninstalled_client_has_none()
    {
        var stuck = Client(installed: Now.AddDays(-3));
        Assert.Contains("нет сохранений", stuck.Health(Now));
        Assert.Empty(Client(installed: Now.AddDays(-3), token: Now.AddHours(-1), uninstalled: Now.AddMinutes(-5)).Health(Now));
    }
}

public sealed class ClientReportsTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 12, 0, 0, TimeSpan.Zero);

    private static ClientRow Row(string domain, params string[] health)
    {
        var facts = new ClientFacts(new StoreSetupFacts(Now.AddDays(-1), null, true, 1, true, false, null), "counts", Now.AddHours(-1), null, null,
            null, null);
        return new ClientRow(new StoreRef(1, domain, "counts", "UTC"), facts, ClientStage.Live, health, []);
    }

    [Fact]
    public void The_card_shows_only_plain_details_and_the_changed_field_names()
    {
        var props = new System.Text.Json.Nodes.JsonObject { ["reason"] = "missing_scope", ["ingest_key"] = "k-secret", ["token"] = "eyJ-x" };
        var card = new ClientCardReport(Row("acme.com"), "acme",
            [new ClientTimelineRow(Now, "token_problem", "ab12cd34", props, []),
             new ClientTimelineRow(Now, "settings_saved", "ab12cd34", [], ["FiltersViewModels", "On"])]);
        var csv = ReportCsv.Write(card.TimelineTable);
        Assert.Contains("reason: missing_scope", csv, StringComparison.Ordinal);
        Assert.Contains("FiltersViewModels, On", csv, StringComparison.Ordinal);
        Assert.DoesNotContain("k-secret", csv, StringComparison.Ordinal);
        Assert.DoesNotContain("eyJ", csv, StringComparison.Ordinal);
        Assert.DoesNotContain("acme,", ReportCsv.Write(card.Summary), StringComparison.Ordinal);
    }

    [Fact]
    public void Actions_have_russian_names_and_an_unknown_one_keeps_its_own()
    {
        Assert.Equal("установка", ClientCardReport.ActionName("app_installed"));
        Assert.Equal("открыл настройки", ClientCardReport.ActionName("settings_viewed"));
        Assert.Equal("something_new", ClientCardReport.ActionName("something_new"));
    }

    [Fact]
    public void Only_clients_with_health_flags_need_attention_and_every_stage_is_counted()
    {
        var overview = new CrmOverviewReport(Now, [Row("ok.com"), Row("bad.com", "проблема с токеном")], []);
        Assert.Equal(["bad.com"], overview.Attention.Rows.Select(r => r[0]));
        Assert.Equal(5, overview.Stages.Rows.Count);
        Assert.Equal("2", overview.Stages.Rows.Single(r => r[0] == "работает")[1]);
        var row = new ClientsReport(Now, [Row("ok.com")]).ClientsTable.Rows.Single();
        Assert.Equal(["ok.com", "работает", "ок", "", "0", "—"], row.Take(6));
    }
}
