using System.Collections.Frozen;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace OrangeFilters.Analytics.Stores;

public enum StoreMode { Off, Counts, Full }

public sealed record StoreInfo(int StoreId, string Domain, string? StoreHash, string IngestKey, StoreMode Mode, double SampleRate, string TimeZone);

/// <summary>
/// The stores known to the ingest, by ingest key: a snapshot of analytics.store, read at start and every 5 minutes (design, decision
/// 6). A request never waits for the database: a key that is not in the snapshot is unknown, and when the database is down the last
/// snapshot stays in use.
/// </summary>
public sealed partial class StoreDirectory(NpgsqlDataSource dataSource, ILogger<StoreDirectory> logger)
{
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(5);

    private volatile FrozenDictionary<string, StoreInfo> _byKey = FrozenDictionary<string, StoreInfo>.Empty;
    private long _version;

    /// <summary>Grows by one with every snapshot read.</summary>
    public long Version => Interlocked.Read(ref _version);

    public StoreInfo? Find(string key) => _byKey.GetValueOrDefault(key);

    public async Task<bool> RefreshAsync(CancellationToken cancellationToken)
    {
        try
        {
            var stores = new List<StoreInfo>();
            await using var cmd = dataSource.CreateCommand(
                "SELECT store_id, domain, store_hash, ingest_key, mode, sample_rate, time_zone FROM analytics.store WHERE uninstalled_at IS NULL");
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                stores.Add(new StoreInfo(
                    reader.GetInt32(0), reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetString(2), reader.GetString(3),
                    reader.GetString(4) switch { "counts" => StoreMode.Counts, "full" => StoreMode.Full, _ => StoreMode.Off },
                    reader.GetFloat(5), reader.GetString(6)));
            }
            _byKey = stores.ToFrozenDictionary(s => s.IngestKey, StringComparer.Ordinal);
            Interlocked.Increment(ref _version);
            return true;
        }
        catch (Exception e) when (e is NpgsqlException or TimeoutException or InvalidOperationException)
        {
            LogRefreshFailed(logger, e);
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read analytics.store; the last list of stores stays in use")]
    private static partial void LogRefreshFailed(ILogger logger, Exception e);
}

/// <summary>Reads the stores at start, then every 5 minutes by the service clock.</summary>
public sealed class StoreRefresher(StoreDirectory stores, TimeProvider clock) : Microsoft.Extensions.Hosting.BackgroundService
{
    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        await stores.RefreshAsync(cancellationToken).ConfigureAwait(false);
        await base.StartAsync(cancellationToken).ConfigureAwait(false);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(StoreDirectory.RefreshInterval, clock);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
                await stores.RefreshAsync(stoppingToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
