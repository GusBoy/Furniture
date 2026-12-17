using FurnitureWorker.Application.Jobs;
using FurnitureWorker.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace FurnitureWorker.Tests.Jobs;

public sealed class JobRunnerTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);

    private readonly CountingTimeProvider time = new(Start);

    private JobRunner Runner() => new(time, NullLogger<JobRunner>.Instance);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_job_that_ends_is_completed()
    {
        var ran = false;

        var outcome = await Runner().RunAsync("A", _ => { ran = true; return Task.CompletedTask; }, Ct);

        Assert.Equal(JobOutcome.Completed, outcome);
        Assert.True(ran);
    }

    [Fact]
    public async Task A_job_that_throws_is_failed_and_the_error_does_not_escape()
    {
        var outcome = await Runner().RunAsync("A", _ => throw new InvalidOperationException("boom"), Ct);

        Assert.Equal(JobOutcome.Failed, outcome);
    }

    [Fact]
    public async Task A_job_that_throws_asynchronously_is_failed()
    {
        var outcome = await Runner().RunAsync("A", async _ => { await Task.Yield(); throw new InvalidOperationException("boom"); }, Ct);

        Assert.Equal(JobOutcome.Failed, outcome);
    }

    [Fact]
    public async Task A_job_stopped_by_its_token_is_cancelled()
    {
        using var cts = new CancellationTokenSource();
        var runner = Runner();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var run = runner.RunAsync("A", async ct => { started.SetResult(); await Task.Delay(Timeout.Infinite, ct); }, cts.Token);
        await started.Task;
        await cts.CancelAsync();

        Assert.Equal(JobOutcome.Cancelled, await run);
    }

    [Fact]
    public async Task While_a_job_runs_it_is_busy_since_its_start_and_a_second_run_is_refused()
    {
        var runner = Runner();
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var first = runner.RunAsync("A", async _ => { started.SetResult(); await release.Task; }, Ct);
        await started.Task;
        time.Advance(TimeSpan.FromMinutes(5));

        Assert.Equal(Start, runner.BusySince("A"));
        Assert.Equal(JobOutcome.AlreadyRunning, await runner.RunAsync("A", _ => Task.CompletedTask, Ct));
        Assert.Null(runner.BusySince("B"));

        release.SetResult();
        Assert.Equal(JobOutcome.Completed, await first);
        Assert.Null(runner.BusySince("A"));
    }

    [Fact]
    public async Task A_failed_job_is_not_busy_any_more()
    {
        var runner = Runner();

        await runner.RunAsync("A", _ => throw new InvalidOperationException("boom"), Ct);

        Assert.Null(runner.BusySince("A"));
    }

    [Fact]
    public async Task Different_jobs_run_at_the_same_time()
    {
        var runner = Runner();
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var a = runner.RunAsync("A", _ => release.Task, Ct);
        var b = await runner.RunAsync("B", _ => Task.CompletedTask, Ct);

        Assert.Equal(JobOutcome.Completed, b);
        release.SetResult();
        Assert.Equal(JobOutcome.Completed, await a);
    }

    [Fact]
    public async Task A_background_start_runs_once_until_it_ends_and_drain_waits_for_it()
    {
        var runner = Runner();
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var runs = 0;

        Assert.True(runner.TryStart("F", async _ => { Interlocked.Increment(ref runs); await release.Task; }, Ct, out _));
        time.Advance(TimeSpan.FromMinutes(1));
        Assert.False(runner.TryStart("F", _ => Task.CompletedTask, Ct, out var since));
        Assert.Equal(Start, since);

        var drain = runner.DrainAsync(Ct);
        Assert.False(drain.IsCompleted);
        release.SetResult();
        await drain;

        Assert.Equal(1, runs);
        Assert.Null(runner.BusySince("F"));
        Assert.True(runner.TryStart("F", _ => Task.CompletedTask, Ct, out _));
        await runner.DrainAsync(Ct);
    }

    [Fact]
    public async Task A_failing_background_run_does_not_fail_the_drain()
    {
        var runner = Runner();

        Assert.True(runner.TryStart("F", _ => throw new InvalidOperationException("boom"), Ct, out _));
        await runner.DrainAsync(Ct);

        Assert.Null(runner.BusySince("F"));
    }
}
