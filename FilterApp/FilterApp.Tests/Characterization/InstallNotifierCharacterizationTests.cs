using FilterApp.Application.Install;
using FilterApp.Application.Stores;
using FilterApp.Tests.Fakes;
using FurnitureDatabase;
using LegacyNotifier = FilterAppWeb.Helper.InstallNotifier;

namespace FilterApp.Tests.Characterization;

/// <summary>
/// The legacy InstallNotifier (compiled unchanged) and the new InstallNotificationService get the same sequence of
/// install callbacks at the same times; they must decide the same way every time.
/// </summary>
public sealed class InstallNotifierCharacterizationTests
{
    public sealed record Callback(string Store, UpsertOutcome Upsert, int MinutesLater, bool SendFails);

    public static TheoryData<Callback[]> Scenarios => new()
    {
        new[] { new Callback("abc", UpsertOutcome.Inserted, 0, false) },
        new[] { new Callback("abc", UpsertOutcome.Unchanged, 0, false) },
        new[]
        {
            new Callback("abc", UpsertOutcome.Inserted, 0, false),
            new Callback("abc", UpsertOutcome.TokenChanged, 3, false),
            new Callback("ABC", UpsertOutcome.TokenChanged, 3, false),
            new Callback("def", UpsertOutcome.Inserted, 0, false),
            new Callback("abc", UpsertOutcome.TokenChanged, 4, false),
        },
        new[]
        {
            new Callback("abc", UpsertOutcome.Inserted, 0, true),
            new Callback("abc", UpsertOutcome.Inserted, 1, false),
            new Callback("abc", UpsertOutcome.Unchanged, 20, false),
        },
    };

    [Theory]
    [MemberData(nameof(Scenarios))]
    public async Task Decides_like_the_legacy_notifier(Callback[] callbacks)
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 12, 17, 10, 0, 0, TimeSpan.Zero));
        var legacy = new LegacyNotifier(() => clock.GetUtcNow());
        var current = new InstallNotificationService(clock);

        foreach (var step in callbacks)
        {
            clock.Advance(TimeSpan.FromMinutes(step.MinutesLater));
            Task Send() => step.SendFails ? Task.FromException(new InvalidOperationException("smtp")) : Task.CompletedTask;

            var old = await legacy.NotifyAsync(step.Store, (FilterAppUpsertResult)(int)step.Upsert, Send);
            var now = await current.NotifyAsync(StoreHash.Parse(step.Store), step.Upsert, _ => Send(), TestContext.Current.CancellationToken);

            Assert.Equal(old.ToString(), now.ToString());
        }
    }

    [Fact]
    public void Uses_the_same_window() => Assert.Equal(LegacyNotifier.DefaultWindow, InstallNotificationService.DefaultWindow);
}
