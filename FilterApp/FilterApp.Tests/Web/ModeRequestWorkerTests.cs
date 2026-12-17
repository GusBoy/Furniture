using FilterApp.Application.Abstractions;
using FilterApp.Application.Settings;
using FilterApp.Tests.Application;
using FilterApp.Web.Analytics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace FilterApp.Tests.Web;

/// <summary>Task 5.3.1: the app's worker applies the console's mode requests and marks each with its outcome.</summary>
public sealed class ModeRequestWorkerTests
{
    private readonly HandlerFixture f = new();
    private readonly FakeModeRequests requests = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private ModeRequestWorker Worker()
    {
        var services = new ServiceCollection().AddScoped(_ => f.ApplyMode()).BuildServiceProvider();
        return new ModeRequestWorker(requests, services.GetRequiredService<IServiceScopeFactory>(), f.Clock, NullLogger<ModeRequestWorker>.Instance);
    }

    [Fact]
    public async Task Each_waiting_request_is_applied_and_marked_with_its_outcome()
    {
        f.Installed();
        f.WithSettings();
        requests.Waiting.Add(new ModeRequest(1, f.Hash, "full", 0.5));
        requests.Waiting.Add(new ModeRequest(2, StoreHash.Parse("gone99"), "off", null));

        Assert.Equal(2, await Worker().RunOnceAsync(Ct));

        Assert.Equal([(1L, ModeRequestOutcome.Applied), (2L, ModeRequestOutcome.NotInstalled)], requests.Marked);
        Assert.Equal("full", f.Settings.Get(HandlerFixture.Store)!.CurrentAnalyticsMode());
    }

    [Fact]
    public async Task A_broken_analytics_database_is_survived_and_nothing_is_applied()
    {
        requests.ReadFails = true;

        Assert.Equal(0, await Worker().RunOnceAsync(Ct));
        Assert.Empty(requests.Marked);
    }

    [Fact]
    public async Task One_failed_mark_does_not_stop_the_next_request()
    {
        f.Installed();
        f.WithSettings();
        requests.Waiting.Add(new ModeRequest(1, f.Hash, "full", null));
        requests.Waiting.Add(new ModeRequest(2, f.Hash, "off", null));
        requests.FailMarkOf = 1;

        Assert.Equal(1, await Worker().RunOnceAsync(Ct));
        Assert.Equal([(2L, ModeRequestOutcome.Applied)], requests.Marked);
        Assert.Equal("off", f.Settings.Get(HandlerFixture.Store)!.CurrentAnalyticsMode());
    }

    [Theory]
    [InlineData(ModeRequestOutcome.Applied, "applied")]
    [InlineData(ModeRequestOutcome.NotInstalled, "not_installed")]
    [InlineData(ModeRequestOutcome.NotReady, "not_ready")]
    [InlineData(ModeRequestOutcome.Failed, "failed")]
    public void Outcomes_are_kept_as_the_console_reads_them(ModeRequestOutcome outcome, string kept) =>
        Assert.Equal(kept, PostgresModeRequests.Result(outcome));

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("Host=analytics.invalid;Username=of_modes;Database=analytics", true)]
    public void The_worker_runs_only_with_its_connection_string(string? connection, bool runs)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:AnalyticsModes"] = connection })
            .Build();
        var services = new ServiceCollection().AddSingleton(TimeProvider.System).AddModeRequests(configuration);

        Assert.Equal(runs, services.Any(d => d.ImplementationType == typeof(ModeRequestWorker)));
        Assert.Equal(runs, services.Any(d => d.ServiceType == typeof(IModeRequests)));
        Assert.All(services.Where(d => d.ServiceType == typeof(IHostedService)), d => Assert.Equal(typeof(ModeRequestWorker), d.ImplementationType));
    }

    private sealed class FakeModeRequests : IModeRequests
    {
        public List<ModeRequest> Waiting { get; } = [];

        public List<(long, ModeRequestOutcome)> Marked { get; } = [];

        public bool ReadFails { get; set; }

        public long? FailMarkOf { get; set; }

        public Task<IReadOnlyList<ModeRequest>> PendingAsync(int max, CancellationToken cancellationToken) =>
            ReadFails ? throw new InvalidOperationException("analytics down") : Task.FromResult<IReadOnlyList<ModeRequest>>([.. Waiting.Take(max)]);

        public Task<bool> MarkAsync(long id, ModeRequestOutcome outcome, CancellationToken cancellationToken)
        {
            if (id == FailMarkOf) throw new InvalidOperationException("analytics down");
            Marked.Add((id, outcome));
            return Task.FromResult(true);
        }
    }
}
