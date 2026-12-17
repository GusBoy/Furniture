using FurnitureWorker.Application.Jobs;

namespace FurnitureWorker.Tests.Jobs;

public sealed class StartupPlanTests
{
    private static string[] Names(IEnumerable<JobDefinition> jobs) => jobs.Select(j => j.Name).ToArray();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(" , ,")]
    public void No_names_is_the_normal_service(string? setting)
    {
        var plan = StartupPlan.Create(setting);

        Assert.Empty(plan.RunFirst);
        Assert.Equal(Names(JobCatalog.All.Where(j => j.Scheduled)), Names(plan.Schedule));
        Assert.Empty(plan.Unknown);
    }

    [Fact]
    public void A_one_off_command_runs_once_and_nothing_is_scheduled()
    {
        var plan = StartupPlan.Create("FillComplexSku");

        Assert.Equal(["FillComplexSku"], Names(plan.RunFirst));
        Assert.Empty(plan.Schedule);
    }

    [Fact]
    public void Names_are_trimmed_and_run_in_the_given_order_then_the_repeating_ones_go_on_daily()
    {
        // The legacy split did not trim: " ApiPage" matched no case and silently did nothing.
        var plan = StartupPlan.Create("ExportRemap, FillComplexSku ,ApiPage");

        Assert.Equal(["ExportRemap", "FillComplexSku", "ApiPage"], Names(plan.RunFirst));
        Assert.Equal(["ExportRemap", "ApiPage"], Names(plan.Schedule));
    }

    [Fact]
    public void A_job_that_never_restarted_its_timer_is_not_scheduled_after_its_first_run()
    {
        var plan = StartupPlan.Create("ExportShopifyCustomer,DirectByCustomer");

        Assert.Equal(["ExportShopifyCustomer", "DirectByCustomer"], Names(plan.RunFirst));
        Assert.Empty(plan.Schedule);
    }

    [Fact]
    public void Unknown_names_are_reported_and_the_rest_still_run()
    {
        var plan = StartupPlan.Create("Nope,FillComplexSku,allprocess");

        Assert.Equal(["Nope", "allprocess"], plan.Unknown);
        Assert.Equal(["FillComplexSku"], Names(plan.RunFirst));
    }

    [Fact]
    public void A_name_given_twice_runs_once()
    {
        var plan = StartupPlan.Create("ApiPage,ApiPage");

        Assert.Equal(["ApiPage"], Names(plan.RunFirst));
        Assert.Equal(["ApiPage"], Names(plan.Schedule));
    }

    [Fact]
    public void A_worker_that_has_only_the_filter_job_schedules_only_the_filter_job()
    {
        var plan = StartupPlan.Create(null, ["StartFilter"]);

        Assert.Empty(plan.RunFirst);
        Assert.Equal(["StartFilter"], plan.Schedule.Select(j => j.Name));
        Assert.Empty(plan.Unknown);
    }

    [Fact]
    public void A_job_this_worker_cannot_run_counts_as_unknown()
    {
        var plan = StartupPlan.Create("FillComplexSku,StartFilter", ["StartFilter"]);

        Assert.Equal(["StartFilter"], plan.RunFirst.Select(j => j.Name));
        Assert.Equal(["FillComplexSku"], plan.Unknown);
    }
}
