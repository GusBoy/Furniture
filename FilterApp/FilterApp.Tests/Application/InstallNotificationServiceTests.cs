using FilterApp.Application.Install;
using FilterApp.Application.Stores;
using FilterApp.Tests.Fakes;

namespace FilterApp.Tests.Application;

public sealed class InstallNotificationServiceTests
{
    private static readonly StoreHash Store = StoreHash.Parse("abc");
    private readonly ManualTimeProvider clock = new(new DateTimeOffset(2026, 12, 17, 10, 0, 0, TimeSpan.Zero));
    private int sends;

    private Task Send(CancellationToken _)
    {
        sends++;
        return Task.CompletedTask;
    }

    [Fact]
    public async Task A_new_store_is_notified()
    {
        var service = new InstallNotificationService(clock);
        Assert.Equal(InstallNotifyOutcome.Sent, await service.NotifyAsync(Store, UpsertOutcome.Inserted, Send, TestContext.Current.CancellationToken));
        Assert.Equal(1, sends);
    }

    [Fact]
    public async Task A_repeated_callback_with_the_same_token_is_not_notified()
    {
        var service = new InstallNotificationService(clock);
        Assert.Equal(InstallNotifyOutcome.SkippedSameToken, await service.NotifyAsync(Store, UpsertOutcome.Unchanged, Send, TestContext.Current.CancellationToken));
        Assert.Equal(0, sends);
    }

    [Fact]
    public async Task The_same_store_is_notified_at_most_once_per_window()
    {
        var service = new InstallNotificationService(clock);
        await service.NotifyAsync(Store, UpsertOutcome.Inserted, Send, TestContext.Current.CancellationToken);

        clock.Advance(TimeSpan.FromMinutes(9));
        Assert.Equal(InstallNotifyOutcome.SkippedRecent, await service.NotifyAsync(Store, UpsertOutcome.TokenChanged, Send, TestContext.Current.CancellationToken));

        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(InstallNotifyOutcome.Sent, await service.NotifyAsync(Store, UpsertOutcome.TokenChanged, Send, TestContext.Current.CancellationToken));
        Assert.Equal(2, sends);
    }

    [Fact]
    public async Task A_failed_send_frees_the_slot_for_a_retry()
    {
        var service = new InstallNotificationService(clock);
        Assert.Equal(InstallNotifyOutcome.Failed,
            await service.NotifyAsync(Store, UpsertOutcome.Inserted, _ => throw new InvalidOperationException("smtp"), TestContext.Current.CancellationToken));
        Assert.Equal(InstallNotifyOutcome.Sent, await service.NotifyAsync(Store, UpsertOutcome.Inserted, Send, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Two_concurrent_callbacks_send_once()
    {
        var service = new InstallNotificationService(clock);
        var gate = new TaskCompletionSource();
        var first = service.NotifyAsync(Store, UpsertOutcome.Inserted, async _ => { await gate.Task; sends++; }, TestContext.Current.CancellationToken);
        var second = await service.NotifyAsync(Store, UpsertOutcome.Inserted, Send, TestContext.Current.CancellationToken);
        gate.SetResult();

        Assert.Equal(InstallNotifyOutcome.SkippedRecent, second);
        Assert.Equal(InstallNotifyOutcome.Sent, await first);
        Assert.Equal(1, sends);
    }

    [Fact]
    public void The_default_window_is_ten_minutes() =>
        Assert.Equal(TimeSpan.FromMinutes(10), new InstallNotificationService(clock).Window);
}
