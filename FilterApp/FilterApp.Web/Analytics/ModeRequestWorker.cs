using FilterApp.Application.Abstractions;
using FilterApp.Application.Settings;
using Npgsql;
using OrangeFilters.Analytics.Reports;

namespace FilterApp.Web.Analytics;

/// <summary>
/// Applies the modes Gus asks for in the console (task 5.3.1): once a minute it takes the waiting requests, applies each with
/// <see cref="ApplyModeRequest"/> and marks it with the outcome the console's card shows. A failure of the analytics database
/// is logged and the next round tries again; one store's failure does not stop the others.
/// </summary>
internal sealed partial class ModeRequestWorker(
    IModeRequests requests, IServiceScopeFactory scopes, TimeProvider time, ILogger<ModeRequestWorker> logger) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    public const int Batch = 20;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, time);
        do
        {
            await RunOnceAsync(stoppingToken).ConfigureAwait(false);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
    }

    /// <summary>One round; the number of requests marked.</summary>
    public async Task<int> RunOnceAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<ModeRequest> pending;
        try
        {
            pending = await requests.PendingAsync(Batch, cancellationToken).ConfigureAwait(false);
        }
#pragma warning disable CA1031 // the analytics database is optional for the app: log and try on the next round
        catch (Exception e) when (e is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
        {
            LogReadFailed(logger, e);
            return 0;
        }

        var marked = 0;
        foreach (var request in pending)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var outcome = await scope.ServiceProvider.GetRequiredService<ApplyModeRequest>()
                    .HandleAsync(request, cancellationToken).ConfigureAwait(false);
                if (await requests.MarkAsync(request.Id, outcome, cancellationToken).ConfigureAwait(false)) marked++;
            }
#pragma warning disable CA1031 // one store's failure must not stop the others; the request waits for the next round
            catch (Exception e) when (e is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                LogApplyFailed(logger, e, request.Store.Value);
            }
        }

        return marked;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Reading the console's mode requests failed")]
    private static partial void LogReadFailed(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Store {Store}: applying a console mode request failed")]
    private static partial void LogApplyFailed(ILogger logger, Exception exception, string store);
}

/// <summary>analytics.mode_request through the Reports library, under the analytics_modes login.</summary>
internal sealed class PostgresModeRequests(NpgsqlDataSource source, TimeProvider time) : IModeRequests, IAsyncDisposable
{
    private readonly ModeRequestInbox inbox = new(source);

    public async Task<IReadOnlyList<ModeRequest>> PendingAsync(int max, CancellationToken cancellationToken)
    {
        var list = new List<ModeRequest>();
        foreach (var r in await inbox.PendingAsync(max, cancellationToken).ConfigureAwait(false))
        {
            // a hash the app would refuse cannot be one of its stores: it is left waiting and shows as such on the card
            if (StoreHash.TryParse(r.StoreHash, out var store)) list.Add(new ModeRequest(r.Id, store, r.Mode, r.SampleRate));
        }

        return list;
    }

    public Task<bool> MarkAsync(long id, ModeRequestOutcome outcome, CancellationToken cancellationToken) =>
        inbox.MarkAsync(id, Result(outcome), time.GetUtcNow(), cancellationToken);

    public static string Result(ModeRequestOutcome outcome) => outcome switch
    {
        ModeRequestOutcome.Applied => ModeRequestResults.Applied,
        ModeRequestOutcome.NotInstalled => ModeRequestResults.NotInstalled,
        ModeRequestOutcome.NotReady => ModeRequestResults.NotReady,
        _ => ModeRequestResults.Failed,
    };

    public ValueTask DisposeAsync() => source.DisposeAsync();
}

public static class ModeRequestRegistration
{
    public const string ConnectionName = "AnalyticsModes";

    /// <summary>The worker runs only when "ConnectionStrings:AnalyticsModes" is set (a login in analytics_modes).</summary>
    public static IServiceCollection AddModeRequests(this IServiceCollection services, IConfiguration configuration)
    {
        if (configuration.GetConnectionString(ConnectionName) is { Length: > 0 } connection)
        {
            services.AddSingleton<IModeRequests>(sp => new PostgresModeRequests(NpgsqlDataSource.Create(connection), sp.GetRequiredService<TimeProvider>()));
            services.AddHostedService<ModeRequestWorker>();
        }

        return services;
    }
}
