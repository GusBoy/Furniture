using System.Globalization;
using FurnitureWorker.Application.Jobs;
using FurnitureWorker.Application.Scheduling;

namespace FurnitureWorker.Specs.Steps;

[Binding]
public sealed class ScheduleSteps
{
    private static readonly TimeZoneInfo Chisinau = TimeZoneInfo.FindSystemTimeZoneById("Europe/Chisinau");

    private DateTimeOffset now;
    private TimeSpan? delay;
    private StartupPlan? plan;

    [Given(@"^the clock in Chisinau shows (\d{4}-\d{2}-\d{2} \d{2}:\d{2})$")]
    public void GivenTheClock(string local)
    {
        var wall = DateTime.ParseExact(local, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        now = new DateTimeOffset(wall, Chisinau.GetUtcOffset(wall));
    }

    [When("the job time is {string}")]
    public void WhenTheJobTimeIs(string time) => delay = NextRun.Delay(JobTime.Parse(time), longPeriod: false, now, Chisinau);

    [Then(@"^the job waits (\d+) hours?$")]
    public void ThenTheJobWaits(int hours) => Assert.Equal(TimeSpan.FromHours(hours), delay);

    [Then("the job never runs")]
    public void ThenTheJobNeverRuns() => Assert.Null(delay);

    [When("the service starts with {string}")]
    public void WhenTheServiceStartsWith(string runOnStart) => plan = StartupPlan.Create(runOnStart);

    [Then("these jobs run first, in this order:")]
    public void ThenTheseJobsRunFirst(DataTable table) =>
        Assert.Equal(table.Rows.Select(r => r["job"]), plan!.RunFirst.Select(j => j.Name));

    [Then("these jobs then go on on their daily time:")]
    public void ThenTheseJobsGoOn(DataTable table) =>
        Assert.Equal(table.Rows.Select(r => r["job"]), plan!.Schedule.Select(j => j.Name));

    [Then("no job runs first")]
    public void ThenNoJobRunsFirst() => Assert.Empty(plan!.RunFirst);

    [Then("the operator is told that {string} is not a job")]
    public void ThenTheOperatorIsTold(string name) => Assert.Contains(name, plan!.Unknown);
}
