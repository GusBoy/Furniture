using FurnitureWorker.Application.Jobs;
using FurnitureWorker.Application.Options;
using FurnitureWorker.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace FurnitureWorker.Tests.Jobs;

/// <summary>The timer loop on a fake clock (UTC as the local zone): 01:00 now, the job at 02:00.</summary>
public sealed class JobSchedulerTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 17, 1, 0, 0, TimeSpan.Zero);

    private readonly CountingTimeProvider time = new(Start);
    private readonly RecordingBodies bodies = new();

    private JobScheduler Scheduler(WorkerOptions options) =>
        new(new JobRunner(time, NullLogger<JobRunner>.Instance), bodies, Opt.Of(options), time, NullLogger<JobScheduler>.Instance);

    private static JobDefinition Job(string name) => JobCatalog.Find(name)!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public void The_time_comes_from_the_schedule_by_the_legacy_key_in_any_case()
    {
        var options = Opt.Worker(schedule: [("ashleyupdatebypagetime", "02:00"), ("AllProcessImportAndExport", "")]);
        var scheduler = Scheduler(options);

        Assert.Equal(TimeSpan.FromHours(2), scheduler.TimeOf(Job("ApiPage")).Value);
        Assert.True(scheduler.TimeOf(Job("AllProcess")).IsNever);
        Assert.True(scheduler.TimeOf(Job("ApiDetails")).IsNever);
        Assert.True(scheduler.TimeOf(Job("FillComplexSku")).IsNever);
    }

    [Fact]
    public async Task A_repeating_job_runs_at_its_time_every_day()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var loop = Scheduler(Opt.Worker(schedule: [("AshleyUpdateByPageTime", "02:00")])).RunLoopAsync(Job("ApiPage"), cts.Token);

        await time.WaitForTimersAsync(1);
        time.Advance(TimeSpan.FromMinutes(59));
        await Task.Delay(50, Ct);
        Assert.Equal(0, bodies.Runs("ApiPage"));

        time.Advance(TimeSpan.FromMinutes(1));
        await Wait.UntilAsync(() => bodies.Runs("ApiPage") == 1);

        await time.WaitForTimersAsync(2);
        time.Advance(TimeSpan.FromHours(23) + TimeSpan.FromMinutes(59));
        await Task.Delay(50, Ct);
        Assert.Equal(1, bodies.Runs("ApiPage"));

        time.Advance(TimeSpan.FromMinutes(1));
        await Wait.UntilAsync(() => bodies.Runs("ApiPage") == 2);

        await cts.CancelAsync();
        await loop;
    }

    [Fact]
    public async Task A_failed_run_waits_for_the_next_day_instead_of_stopping()
    {
        bodies.Set("ApiPage", _ => throw new InvalidOperationException("boom"));
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var loop = Scheduler(Opt.Worker(schedule: [("AshleyUpdateByPageTime", "02:00")])).RunLoopAsync(Job("ApiPage"), cts.Token);

        await time.WaitForTimersAsync(1);
        time.Advance(TimeSpan.FromHours(1));
        await Wait.UntilAsync(() => bodies.Runs("ApiPage") == 1);
        await time.WaitForTimersAsync(2);

        Assert.False(loop.IsCompleted);
        await cts.CancelAsync();
        await loop;
    }

    [Fact]
    public async Task A_job_that_never_restarted_its_timer_runs_once()
    {
        var loop = Scheduler(Opt.Worker(schedule: [("AshleyDirectUpdateByPageTime", "02:00")])).RunLoopAsync(Job("DirectByCustomer"), Ct);

        await time.WaitForTimersAsync(1);
        time.Advance(TimeSpan.FromHours(1));
        await loop.WaitAsync(TimeSpan.FromSeconds(5), Ct);

        Assert.Equal(1, bodies.Runs("DirectByCustomer"));
    }

    [Fact]
    public async Task A_job_without_a_time_never_runs()
    {
        await Scheduler(Opt.Worker()).RunLoopAsync(Job("ApiPage"), Ct).WaitAsync(TimeSpan.FromSeconds(5), Ct);

        Assert.Empty(bodies.Events);
    }

    [Fact]
    public async Task A_long_period_job_waits_its_minutes_again_after_each_run()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var loop = Scheduler(Opt.Worker(schedule: [("ExportAuditProductsDelete", "0:30")]))
            .RunLoopAsync(Job("DeleteShopifyProductsDoesnotExits"), cts.Token);

        await time.WaitForTimersAsync(1);
        time.Advance(TimeSpan.FromMinutes(30));
        await Wait.UntilAsync(() => bodies.Runs("DeleteShopifyProductsDoesnotExits") == 1);
        await time.WaitForTimersAsync(2);
        time.Advance(TimeSpan.FromMinutes(30));
        await Wait.UntilAsync(() => bodies.Runs("DeleteShopifyProductsDoesnotExits") == 2);

        await cts.CancelAsync();
        await loop;
    }

    [Fact]
    public async Task Stopping_the_worker_ends_the_loop_without_an_error()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var loop = Scheduler(Opt.Worker(schedule: [("AshleyUpdateByPageTime", "02:00")])).RunLoopAsync(Job("ApiPage"), cts.Token);
        await time.WaitForTimersAsync(1);

        await cts.CancelAsync();
        await loop.WaitAsync(TimeSpan.FromSeconds(5), Ct);

        Assert.Equal(0, bodies.Runs("ApiPage"));
    }
}
