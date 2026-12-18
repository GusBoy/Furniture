namespace FilterStoreTransfer.Tests;

public sealed class TransferPlanTests
{
    private static StoreRow Row(string? store, string token = "t1", string? status = null, DateTime? lastSync = null, Guid? id = null) =>
        new(id ?? Guid.NewGuid(), store, "Name " + store, store + ".example", "client", token, "dav-user", "dav-token", "https://dav",
            false, false, "owner@example.com", "", "1", "owner@example.com", status, lastSync, null, true, null);

    [Fact]
    public void A_store_PostgreSQL_does_not_have_is_copied_whole_with_its_run_columns()
    {
        var source = Row("a", status: "Filter data: x", lastSync: new DateTime(2026, 12, 1));

        var plan = TransferPlan.Create([source], [], deleteMissing: false, sourceRowCount: 1);

        Assert.Equal([source], plan.Insert);
        Assert.Empty(plan.Update);
    }

    [Fact]
    public void A_changed_store_is_updated_on_the_PostgreSQL_record_id()
    {
        var target = Row("a", token: "t1");
        var source = Row("a", token: "t2");

        var plan = TransferPlan.Create([source], [target], deleteMissing: false, sourceRowCount: 1);

        Assert.Equal(target.SettingsId, Assert.Single(plan.Update).SettingsId);
        Assert.Equal("t2", plan.Update[0].AccessToken);
    }

    [Fact]
    public void Run_columns_alone_do_not_make_a_change_because_PostgreSQL_has_the_newer_run()
    {
        var target = Row("a", status: "", lastSync: new DateTime(2026, 12, 18));
        var source = target with { SettingsId = Guid.NewGuid(), CurrentStatus = "old", LastSync = new DateTime(2026, 12, 1), LastRunReport = "{}" };

        var plan = TransferPlan.Create([source], [target], deleteMissing: false, sourceRowCount: 1);

        Assert.True(plan.IsEmpty);
        Assert.Equal(1, plan.Unchanged);
    }

    [Fact]
    public void A_store_gone_from_SQL_Server_is_deleted_only_when_asked()
    {
        var target = Row("gone");

        Assert.Empty(TransferPlan.Create([], [target], deleteMissing: false, sourceRowCount: 0).Delete);
        Assert.Equal([target], TransferPlan.Create([], [target], deleteMissing: true, sourceRowCount: 0).Delete);
    }

    [Fact]
    public void Records_without_a_store_are_matched_by_their_id()
    {
        var id = Guid.NewGuid();

        var plan = TransferPlan.Create([Row(null, id: id)], [Row(null, id: id)], deleteMissing: true, sourceRowCount: 1);

        Assert.True(plan.IsEmpty);
    }

    [Fact]
    public void Duplicate_rows_SQL_Server_never_used_are_counted_as_left_out() =>
        Assert.Equal(2, TransferPlan.Create([Row("a")], [], deleteMissing: false, sourceRowCount: 3).SkippedDuplicates);

    [Fact]
    public void The_report_names_stores_but_never_a_token_or_a_credential()
    {
        var plan = TransferPlan.Create([Row("a", token: "secret-token")], [], deleteMissing: false, sourceRowCount: 1);

        var report = Transfer.Report(plan, 1, 0, apply: false);

        Assert.Contains("To insert: 1 (a)", report, StringComparison.Ordinal);
        Assert.DoesNotContain("secret-token", report, StringComparison.Ordinal);
        Assert.DoesNotContain("dav-token", report, StringComparison.Ordinal);
        Assert.DoesNotContain("owner@example.com", report, StringComparison.Ordinal);
    }
}
