using FurnitureWorker.Application.Boxes;
using FurnitureWorker.Application.Jobs;
using FurnitureWorker.Application.Options;
using FurnitureWorker.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace FurnitureWorker.Tests.Jobs;

public sealed class WorkerOrchestratorTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 17, 1, 0, 0, TimeSpan.Zero);

    private readonly CountingTimeProvider time = new(Start);
    private readonly RecordingBodies bodies = new();
    private readonly InMemorySkuBoxSource boxSource = new();
    private SkuBoxCache? boxes;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private WorkerOrchestrator Orchestrator(WorkerOptions options)
    {
        var runner = new JobRunner(time, NullLogger<JobRunner>.Instance);
        boxes = new SkuBoxCache(boxSource, NullLogger<SkuBoxCache>.Instance);
        var scheduler = new JobScheduler(runner, bodies, Opt.Of(options), time, NullLogger<JobScheduler>.Instance);
        return new WorkerOrchestrator(scheduler, runner, bodies, boxes, Opt.Of(options), NullLogger<WorkerOrchestrator>.Instance);
    }

    [Fact]
    public async Task The_normal_service_loads_the_boxes_and_waits_for_the_job_times()
    {
        boxSource.Rows.Add(new SkuBox("A1", "Beds", "[]", 1));
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var run = Orchestrator(Opt.Worker(schedule: [("AllProcessImportAndExport", "02:00")])).RunAsync(cts.Token);

        await Wait.UntilAsync(() => boxes!.IsLoaded);
        await time.WaitForTimersAsync(1);
        Assert.Empty(bodies.Events);

        time.Advance(TimeSpan.FromHours(1));
        await Wait.UntilAsync(() => bodies.Runs("AllProcess") == 1);

        await cts.CancelAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(5), Ct);
    }

    [Fact]
    public async Task Start_jobs_run_one_after_another_then_the_repeating_ones_go_on_daily()
    {
        bodies.Set("FillComplexSku", async _ => await Task.Delay(20, Ct));
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var options = Opt.Worker(runOnStart: "FillComplexSku,ExportRemap", schedule: [("ExportBigCommerceTime", "03:00")]);
        var run = Orchestrator(options).RunAsync(cts.Token);

        await Wait.UntilAsync(() => bodies.Runs("ExportRemap") == 1);
        Assert.Equal(["start:FillComplexSku", "end:FillComplexSku", "start:ExportRemap", "end:ExportRemap"], bodies.Events);
        await Wait.UntilAsync(() => boxes!.IsLoaded);

        await time.WaitForTimersAsync(1);
        time.Advance(TimeSpan.FromHours(2));
        await Wait.UntilAsync(() => bodies.Runs("ExportRemap") == 2);
        Assert.Equal(1, bodies.Runs("FillComplexSku"));

        await cts.CancelAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(5), Ct);
    }

    [Fact]
    public async Task A_failing_start_job_does_not_stop_the_next_one()
    {
        bodies.Set("FillComplexSku", _ => throw new InvalidOperationException("boom"));
        var run = Orchestrator(Opt.Worker(runOnStart: "FillComplexSku,OptionsSetDefault")).RunAsync(Ct);

        await run.WaitAsync(TimeSpan.FromSeconds(5), Ct);

        Assert.Equal(1, bodies.Runs("OptionsSetDefault"));
    }

    [Fact]
    public async Task With_only_one_off_jobs_the_worker_has_nothing_left_to_run_but_stays_up_for_the_API()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var run = Orchestrator(Opt.Worker(runOnStart: "FillComplexSku")).RunAsync(cts.Token);

        await Wait.UntilAsync(() => bodies.Runs("FillComplexSku") == 1);

        await cts.CancelAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(5), Ct);
    }

    [Fact]
    public async Task A_failed_box_load_does_not_stop_the_jobs()
    {
        boxSource.Failure = new InvalidOperationException("db down");
        var run = Orchestrator(Opt.Worker(runOnStart: "FillComplexSku")).RunAsync(Ct);

        await run.WaitAsync(TimeSpan.FromSeconds(5), Ct);

        Assert.Equal(1, bodies.Runs("FillComplexSku"));
        Assert.False(boxes!.IsLoaded);
        Assert.Equal(1, boxSource.Loads);
    }

    [Fact]
    public async Task Run_now_runs_the_named_jobs_in_order_and_starts_no_timer()
    {
        var result = await Orchestrator(Opt.Worker(schedule: [("ExportBigCommerceTime", "03:00")])).RunNowAsync("FillComplexSku, ExportRemap", Ct);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(["FillComplexSku", "ExportRemap"], result.Outcomes.Select(o => o.Key));
        Assert.All(result.Outcomes, o => Assert.Equal(JobOutcome.Completed, o.Value));
        Assert.Equal(0, time.TimersCreated);
        Assert.Equal(0, boxSource.Loads);
    }

    [Fact]
    public async Task Run_now_runs_nothing_when_a_name_is_unknown()
    {
        var result = await Orchestrator(Opt.Worker()).RunNowAsync("FillComplexSku,Nope", Ct);

        Assert.Equal(2, result.ExitCode);
        Assert.Equal(["Nope"], result.Unknown);
        Assert.Empty(bodies.Events);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" , ")]
    public async Task Run_now_with_no_name_is_an_error(string? names)
    {
        var result = await Orchestrator(Opt.Worker()).RunNowAsync(names, Ct);

        Assert.Equal(2, result.ExitCode);
    }

    [Fact]
    public async Task Run_now_reports_a_failed_job()
    {
        bodies.Set("FillComplexSku", _ => throw new InvalidOperationException("boom"));

        var result = await Orchestrator(Opt.Worker()).RunNowAsync("FillComplexSku,OptionsSetDefault", Ct);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(JobOutcome.Failed, result.Outcomes[0].Value);
        Assert.Equal(JobOutcome.Completed, result.Outcomes[1].Value);
    }
}
