using System.Text;
using OrangeFilters.Analytics.Admin;
using OrangeFilters.Analytics.Reports;
using OrangeFilters.ConsoleApp.Clients;
using Xunit;

namespace OrangeFilters.Analytics.Tests;

/// <summary>The cross-client summary (task 5.7): the catalog report, the funnel row, Gus's profile of a client and the e-mail reader.</summary>
public sealed class CrmSummaryTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 12, 0, 0, TimeSpan.Zero);

    private static AdminParseResult Parse(string json) => AdminParse.Parse(Encoding.UTF8.GetBytes(json));

    // ---------- catalog_reported ----------

    [Fact]
    public void A_catalog_report_is_read_with_its_categories()
    {
        var r = Parse("""
            {"name":"catalog_reported","store":"abc","catalog":{"products":250,"categories":[
              {"id":21,"name":" Sofas ","products":120},{"id":22,"name":"Chairs","products":80},{"id":23,"name":"Lamps","products":0}]}}
            """);
        Assert.Null(r.Error);
        var catalog = r.Request!.Catalog!;
        Assert.Equal(250, catalog.Products);
        Assert.Equal([new AdminCategoryCount(21, "Sofas", 120), new AdminCategoryCount(22, "Chairs", 80), new AdminCategoryCount(23, "Lamps", 0)],
            catalog.Categories);
        Assert.Equal(250, (int)r.Request.Props["products"]!);
        Assert.Equal(3, (int)r.Request.Props["categories"]!);
        Assert.Null(r.Request.User);
    }

    [Theory]
    [InlineData("""{"name":"catalog_reported","store":"abc"}""")]
    [InlineData("""{"name":"catalog_reported","store":"abc","catalog":{"categories":[]}}""")]
    [InlineData("""{"name":"catalog_reported","store":"abc","catalog":{"products":-1,"categories":[]}}""")]
    [InlineData("""{"name":"catalog_reported","store":"abc","catalog":{"products":"12","categories":[]}}""")]
    [InlineData("""{"name":"catalog_reported","store":"abc","catalog":[]}""")]
    public void A_catalog_report_without_a_product_count_is_refused(string json) => Assert.Equal("catalog", Parse(json).Error);

    [Fact]
    public void Broken_categories_are_dropped_and_ids_kept_once()
    {
        var r = Parse("""
            {"name":"catalog_reported","store":"abc","catalog":{"products":5,"categories":[
              {"id":0,"name":"Zero","products":1},{"id":-3,"name":"Minus","products":1},{"id":7,"products":1},{"id":8,"name":"  ","products":1},
              {"id":9,"name":"NoCount"},{"id":10,"name":"Neg","products":-2},{"id":11,"name":"First","products":3},{"id":11,"name":"Again","products":4}]}}
            """);
        Assert.Equal([new AdminCategoryCount(11, "First", 3)], r.Request!.Catalog!.Categories);
    }

    [Fact]
    public void Long_category_names_are_cut_and_the_list_is_capped()
    {
        var categories = string.Join(",", Enumerable.Range(1, AdminParse.MaxCategories + 5)
            .Select(i => $$"""{"id":{{i}},"name":"{{new string('n', AdminParse.MaxCategoryName + 10)}}","products":1}"""));
        var catalog = Parse($$$"""{"name":"catalog_reported","store":"abc","catalog":{"products":1,"categories":[{{{categories}}}]}}""").Request!.Catalog!;
        Assert.Equal(AdminParse.MaxCategories, catalog.Categories.Count);
        Assert.All(catalog.Categories, c => Assert.Equal(AdminParse.MaxCategoryName, c.Name.Length));
    }

    // ---------- the funnel row ----------

    private static FunnelRow Row(ClientStage stage, double installedDaysAgo, DateOnly? first = null, DateTimeOffset? visit = null)
    {
        var installed = Now.AddDays(-installedDaysAgo);
        var facts = new ClientFacts(new StoreSetupFacts(installed, stage == ClientStage.Uninstalled ? Now : null, true, 1, true, false, null), "counts",
            null, null, null, null, null);
        return new FunnelRow(new ClientRow(new StoreRef(1, "a.com", "counts", "UTC"), facts, stage, [], []), first, visit, null, null);
    }

    [Fact]
    public void Days_to_the_first_shopper_count_utc_days_from_the_installation()
    {
        Assert.Equal(3, Row(ClientStage.Live, 10, first: DateOnly.FromDateTime(Now.AddDays(-7).UtcDateTime)).DaysToFirstShopper);
        Assert.Equal(0, Row(ClientStage.Live, 10, first: DateOnly.FromDateTime(Now.AddDays(-12).UtcDateTime)).DaysToFirstShopper);
        Assert.Null(Row(ClientStage.Configured, 10).DaysToFirstShopper);
    }

    [Fact]
    public void An_owner_away_for_30_days_is_a_risk_and_29_is_not()
    {
        Assert.Equal(["30 дн. без входа владельца"], Row(ClientStage.Live, 40, visit: Now.AddDays(-30)).Risk(Now));
        Assert.Empty(Row(ClientStage.Live, 40, visit: Now.AddDays(-29.9)).Risk(Now));
        Assert.Equal(["31 дн. без входа владельца"], Row(ClientStage.Live, 31).Risk(Now)); // no visit: counted from the installation
    }

    [Fact]
    public void Quiet_shoppers_and_a_week_without_setup_are_risks()
    {
        Assert.Equal(["покупатели перестали пользоваться фильтром"], Row(ClientStage.Quiet, 10, visit: Now.AddDays(-1)).Risk(Now));
        Assert.Equal(["не настроил фильтр за неделю"], Row(ClientStage.Installed, 7).Risk(Now));
        Assert.Empty(Row(ClientStage.Installed, 6.9).Risk(Now));
        Assert.Empty(Row(ClientStage.Configured, 7, visit: Now).Risk(Now));
    }

    [Fact]
    public void A_client_that_left_has_no_risk_and_reasons_are_joined()
    {
        Assert.Equal("нет", Row(ClientStage.Uninstalled, 100).RiskText(Now));
        Assert.Equal("40 дн. без входа владельца; покупатели перестали пользоваться фильтром", Row(ClientStage.Quiet, 40).RiskText(Now));
    }

    [Fact]
    public void The_funnel_counts_every_stage()
    {
        var funnel = new[]
        {
            Row(ClientStage.Live, 10, first: DateOnly.FromDateTime(Now.UtcDateTime), visit: Now),
            Row(ClientStage.Quiet, 10, first: DateOnly.FromDateTime(Now.UtcDateTime), visit: Now),
            Row(ClientStage.Installed, 8),
            Row(ClientStage.Uninstalled, 50),
        };
        var report = new AllStoresReport(ReportPeriod.Last(1, DateOnly.FromDateTime(Now.UtcDateTime)), Now, funnel, [], [], [], []);
        Assert.Equal([["Установили", "4"], ["Дошли до первого клика", "2"], ["Работают сейчас", "1"], ["Удалили", "1"], ["Под риском ухода", "2"]],
            report.FunnelTable.Rows);
    }

    [Fact]
    public void The_clients_table_shows_dashes_for_what_is_unknown()
    {
        var report = new AllStoresReport(ReportPeriod.Last(1, DateOnly.FromDateTime(Now.UtcDateTime)), Now, [Row(ClientStage.Configured, 3, visit: Now)],
            [], [], [], []);
        var row = report.ClientsTable.Rows.Single();
        Assert.Equal(["—", "—", "нет", "—", "—", "—", "—", "—"], row.Skip(3).Where((_, i) => i != 2).ToList());
    }

    [Fact]
    public void A_price_is_shown_without_trailing_zeros()
    {
        Assert.Equal("19.9", new ClientProfile("Pro", 19.90m, null, "gus", Now).PriceText);
        Assert.Equal("0", new ClientProfile("Free", 0m, null, "gus", Now).PriceText);
        Assert.Equal("—", new ClientProfile("Pro", null, null, "gus", Now).PriceText);
    }

    // ---------- Gus's profile of a client ----------

    [Theory]
    [InlineData("Pro", "19,90", "дорого", "Pro", "19.90", "дорого")]
    [InlineData(" Pro ", " 1 234.5 ", "  ", "Pro", "1234.5", null)]
    [InlineData("", "", "", null, null, null)]
    [InlineData(null, "0", null, null, "0", null)]
    [InlineData(null, "12.345", null, null, "12.35", null)]
    public void A_profile_is_read(string? plan, string? price, string? reason, string? wantPlan, string? wantPrice, string? wantReason)
    {
        Assert.True(ClientProfiles.TryParse(plan, price, reason, out var input));
        Assert.Equal(wantPlan, input.Plan);
        Assert.Equal(wantPrice, input.MonthlyPrice?.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(wantReason, input.UninstallReason);
    }

    [Theory]
    [InlineData(null, "дорого", null)]
    [InlineData(null, "-1", null)]
    [InlineData(null, "100000000", null)]
    public void A_bad_price_is_refused(string? plan, string? price, string? reason) =>
        Assert.False(ClientProfiles.TryParse(plan, price, reason, out _));

    [Fact]
    public void Too_long_texts_are_refused()
    {
        Assert.False(ClientProfiles.TryParse(new string('p', ClientProfiles.MaxPlan + 1), null, null, out _));
        Assert.True(ClientProfiles.TryParse(new string('p', ClientProfiles.MaxPlan), null, null, out _));
        Assert.False(ClientProfiles.TryParse(null, null, new string('r', ClientProfiles.MaxReason + 1), out _));
        Assert.True(ClientProfiles.TryParse(null, null, new string('r', ClientProfiles.MaxReason), out _));
    }

    // ---------- the owner's e-mail ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Without_a_connection_string_the_console_reads_no_contacts(string? connectionString) =>
        Assert.IsType<NoStoreContacts>(SqlStoreContacts.From(connectionString));

    [Fact]
    public void With_a_connection_string_the_console_reads_the_app_database() =>
        Assert.IsType<SqlStoreContacts>(SqlStoreContacts.From("Server=app.example.invalid;Database=Furniture;User ID=reader;Password=x"));

    [Fact]
    public async Task The_sql_server_reader_opens_read_only_and_gives_up_quickly()
    {
        string? opened = null;
        var reader = SqlStoreContacts.ForSqlServer("Server=app.example.invalid;Database=Furniture;User ID=reader;Password=x", cs =>
        {
            opened = cs;
            throw new InvalidOperationException("no server in a unit test");
        });
        await Assert.ThrowsAsync<InvalidOperationException>(() => reader.ContactAsync("abc", CancellationToken.None));
        var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(opened);
        Assert.Equal(Microsoft.Data.SqlClient.ApplicationIntent.ReadOnly, builder.ApplicationIntent);
        Assert.Equal(SqlStoreContacts.TimeoutSeconds, builder.ConnectTimeout);
        Assert.Equal("Furniture", builder.InitialCatalog);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task A_blank_or_too_long_store_hash_is_not_looked_up(string hash)
    {
        var reader = new SqlStoreContacts(() => throw new InvalidOperationException("must not open"));
        Assert.Equal(StoreContact.Unknown, await reader.ContactAsync(hash, CancellationToken.None));
        Assert.Equal(StoreContact.Unknown, await reader.ContactAsync(new string('a', SqlStoreContacts.MaxStoreHash + 1), CancellationToken.None));
    }
}
