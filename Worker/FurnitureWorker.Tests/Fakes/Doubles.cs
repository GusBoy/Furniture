using System.Collections.Concurrent;
using FurnitureWorker.Application.Boxes;
using FurnitureWorker.Application.Filters;
using FurnitureWorker.Application.Jobs;
using FurnitureWorker.Application.Options;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace FurnitureWorker.Tests.Fakes;

/// <summary>A FakeTimeProvider that counts the timers it made, so a test can wait until a loop is waiting.</summary>
public sealed class CountingTimeProvider : FakeTimeProvider
{
    private int timers;

    public CountingTimeProvider(DateTimeOffset start)
        : base(start)
    {
    }

    public int TimersCreated => Volatile.Read(ref timers);

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        Interlocked.Increment(ref timers);
        return base.CreateTimer(callback, state, dueTime, period);
    }

    /// <summary>Waits (real time) until at least <paramref name="count"/> timers exist, i.e. the code under test is waiting.</summary>
    public Task WaitForTimersAsync(int count) => Wait.UntilAsync(() => TimersCreated >= count);
}

public static class Wait
{
    public static async Task UntilAsync(Func<bool> condition, int timeoutMs = 5000)
    {
        var until = Environment.TickCount64 + timeoutMs;
        while (!condition())
        {
            if (Environment.TickCount64 > until)
            {
                throw new TimeoutException("The condition was not met in time.");
            }

            await Task.Delay(5, TestContext.Current.CancellationToken);
        }
    }
}

/// <summary>Job bodies that record each run (start and end) instead of calling the legacy code.</summary>
public sealed class RecordingBodies : IJobBodies
{
    private readonly object gate = new();
    private readonly List<string> events = [];
    private readonly Dictionary<string, Func<CancellationToken, Task>> overrides = new(StringComparer.Ordinal);

    public IReadOnlyCollection<string> Names => JobCatalog.All.Select(j => j.Name).ToArray();

    /// <summary>"start:Name" and "end:Name", in order.</summary>
    public IReadOnlyList<string> Events
    {
        get
        {
            lock (gate)
            {
                return events.ToArray();
            }
        }
    }

    public int Runs(string name) => Events.Count(e => e == "end:" + name);

    public void Set(string name, Func<CancellationToken, Task> body) => overrides[name] = body;

    public Func<CancellationToken, Task> BodyOf(string name)
    {
        if (JobCatalog.Find(name) is null)
        {
            throw new KeyNotFoundException(name);
        }

        return async ct =>
        {
            Add("start:" + name);
            try
            {
                if (overrides.TryGetValue(name, out var body))
                {
                    await body(ct);
                }
                else
                {
                    await Task.Yield();
                }
            }
            finally
            {
                Add("end:" + name);
            }
        };
    }

    private void Add(string e)
    {
        lock (gate)
        {
            events.Add(e);
        }
    }
}

public sealed class InMemorySkuBoxSource : ISkuBoxSource
{
    public List<SkuBox> Rows { get; } = [];

    public Exception? Failure { get; set; }

    public int Loads { get; private set; }

    public Task<IReadOnlyList<SkuBox>> LoadAllAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Loads++;
        return Failure is { } failure ? Task.FromException<IReadOnlyList<SkuBox>>(failure) : Task.FromResult<IReadOnlyList<SkuBox>>(Rows.ToList());
    }
}

public sealed class InMemoryFilterStores : IFilterStoreSource
{
    public List<FilterStore> Stores { get; } = [];

    public Exception? Failure { get; set; }

    public Task<IReadOnlyList<FilterStore>> ListAsync(CancellationToken cancellationToken) =>
        Failure is { } failure ? Task.FromException<IReadOnlyList<FilterStore>>(failure) : Task.FromResult<IReadOnlyList<FilterStore>>(Stores.ToList());

    public static FilterStore Store(string id, string login, string? domain = null) =>
        new(id, "Store " + id, domain ?? id + ".example.com", "/dav/" + id, login, DontAddCatsToFilter: true, DontLoadProductsFromSubCats: false);
}

/// <summary>A filter feed whose runs wait until the test lets them finish.</summary>
public sealed class GatedFilterFeed : IFilterFeed
{
    private readonly ConcurrentDictionary<string, TaskCompletionSource> gates = new(StringComparer.Ordinal);

    public ConcurrentQueue<string> Started { get; } = new();

    public Task RunAsync(string storeId, CancellationToken cancellationToken)
    {
        Started.Enqueue(storeId);
        return Gate(storeId).Task.WaitAsync(cancellationToken);
    }

    public void Finish(string storeId) => Gate(storeId).TrySetResult();

    public void Fail(string storeId) => Gate(storeId).TrySetException(new InvalidOperationException("feed failed"));

    public void FinishAll()
    {
        foreach (var gate in gates.Values)
        {
            gate.TrySetResult();
        }
    }

    private TaskCompletionSource Gate(string storeId) =>
        gates.GetOrAdd(storeId, _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
}

public static class Opt
{
    public static IOptions<WorkerOptions> Of(WorkerOptions options) => Microsoft.Extensions.Options.Options.Create(options);

    public static IOptionsMonitor<WorkerOptions> Monitor(WorkerOptions options) => new StaticMonitor(options);

    public static WorkerOptions Worker(string clientKey = "key-1", string runOnStart = "", params (string Key, string Value)[] schedule)
    {
        var options = new WorkerOptions { ClientKey = clientKey, RunOnStart = runOnStart, ApiUrl = "http://localhost:8090" };
        foreach (var (key, value) in schedule)
        {
            options.Schedule[key] = value;
        }

        return options;
    }

    private sealed class StaticMonitor(WorkerOptions value) : IOptionsMonitor<WorkerOptions>
    {
        public WorkerOptions CurrentValue => value;

        public WorkerOptions Get(string? name) => value;

        public IDisposable? OnChange(Action<WorkerOptions, string?> listener) => null;
    }
}
