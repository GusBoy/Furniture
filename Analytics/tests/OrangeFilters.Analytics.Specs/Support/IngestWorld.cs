using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using OrangeFilters.Analytics.Writing;

namespace OrangeFilters.Analytics.Specs.Support;

/// <summary>
/// What one scenario shares: the service (started on first use, so the Given steps can set up the database and the clock first),
/// its fake clock, its metrics, and the answers it gave.
/// </summary>
public sealed class IngestWorld : IAsyncDisposable
{
    public const string DesktopUserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36";
    public const string PhoneUserAgent = "Mozilla/5.0 (iPhone; CPU iPhone OS 18_1 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.1 Mobile/15E148 Safari/604.1";
    public const string BotUserAgent = "Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)";

    private readonly ConcurrentDictionary<string, long> _measured = new(StringComparer.Ordinal);
    private WebApplicationFactory<Program>? _factory;
    private MeterListener? _listener;

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2027, 1, 10, 12, 0, 0, TimeSpan.Zero));
    public bool PartitionJobEnabled { get; set; } = true;
    public Dictionary<string, int> StoreIds { get; } = new(StringComparer.Ordinal);
    public List<HttpResponseMessage> Responses { get; } = [];
    public List<TimeSpan> Durations { get; } = [];
    public HttpResponseMessage LastResponse => Responses[^1];
    public bool Stopped { get; private set; }

    public WebApplicationFactory<Program> Factory => _factory ??= Start();

    public IServiceProvider Services => Factory.Services;

    public long Measured(string instrument) => _measured.GetValueOrDefault(instrument);

    private WebApplicationFactory<Program> Start()
    {
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(web =>
        {
            web.UseEnvironment("Specs");
            web.UseSetting("ConnectionStrings:Analytics", Database.As("of_ingest"));
            if (PartitionJobEnabled) web.UseSetting("ConnectionStrings:AnalyticsJobs", Database.As("of_jobs"));
            web.UseSetting("Analytics:WriteInterval", "00:00:00.200");
            web.UseSetting("Analytics:RunNightly", "false"); // the report and deletion specs run the nightly job themselves
            web.UseSetting("Analytics:AdminKey", AdminKey);
            web.UseSetting("Analytics:UserHashKey", "specs: the user hash key, 32 chars");
            web.ConfigureServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(Clock);
                // TestServer has no peer address; the proxy in front of the service is 127.0.0.1, as configured
                services.AddSingleton<IStartupFilter, PeerAddress>();
            });
        });
        _ = factory.Services; // starts the host: the store list and the partitions are read now
        _listener = new MeterListener();
        var metrics = factory.Services.GetRequiredService<AnalyticsMetrics>();
        _listener.InstrumentPublished = (instrument, listener) =>
        {
            if (ReferenceEquals(instrument.Meter, metrics.Meter)) listener.EnableMeasurementEvents(instrument);
        };
        _listener.SetMeasurementEventCallback<long>((instrument, value, _, _) => _measured.AddOrUpdate(instrument.Name, value, (_, v) => v + value));
        _listener.Start();
        return factory;
    }

    public void EnsureStarted() => _ = Factory;

    public async Task<HttpResponseMessage> PostAsync(string origin, string body, string userAgent = DesktopUserAgent, string? forwardedFor = null)
    {
        using var client = Factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/e") { Content = new StringContent(body, Encoding.UTF8, "text/plain") };
        request.Headers.TryAddWithoutValidation("Origin", origin);
        request.Headers.TryAddWithoutValidation("User-Agent", userAgent);
        if (forwardedFor is not null) request.Headers.TryAddWithoutValidation("X-Forwarded-For", forwardedFor);
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        var response = await client.SendAsync(request);
        Durations.Add(System.Diagnostics.Stopwatch.GetElapsedTime(started));
        Responses.Add(response);
        return response;
    }

    /// <summary>The server key of POST /a in these specs (in production: an environment variable of both services).</summary>
    public const string AdminKey = "specs: the admin server key, 32 c";

    /// <summary>POST /a as FilterAppWeb's AdminTracker sends it.</summary>
    public async Task<HttpResponseMessage> PostAdminAsync(string body, string? key = AdminKey)
    {
        using var client = Factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/a") { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        if (key is not null) request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + key);
        var response = await client.SendAsync(request);
        Responses.Add(response);
        return response;
    }

    /// <summary>A batch as the storefront client sends it (tracking-plan.json).</summary>
    public JsonObject Batch(string key, int events, string name = "filter_apply", string? bid = null, string? vid = null, int seqFrom = 0)
    {
        var e = new JsonArray();
        for (var i = 0; i < events; i++) e.Add(Event(name, seqFrom + i));
        var batch = new JsonObject
        {
            ["sv"] = 1, ["k"] = key, ["pv"] = Id("pv-" + Guid.NewGuid()), ["bid"] = bid is null ? Id("b-" + Guid.NewGuid()) : Id(bid), ["e"] = e,
        };
        if (vid is not null) { batch["vid"] = Id(vid); batch["sid"] = Id("s-" + vid); }
        return batch;
    }

    public JsonObject Event(string name, int seq, string value = "red") => new()
    {
        ["n"] = name, ["t"] = Clock.GetUtcNow().ToUnixTimeMilliseconds(), ["q"] = seq, ["pt"] = "category", ["cat"] = 12, ["v"] = "1.0.0",
        ["f"] = "color", ["val"] = value,
    };

    /// <summary>Labels such as "b-1" become the same UUID every time.</summary>
    public static string Id(string label) => new Guid(SHA256.HashData(Encoding.UTF8.GetBytes(label)).AsSpan(0, 16)).ToString();

    /// <summary>Waits until every accepted event has been written (or the time is up).</summary>
    public async Task WaitWrittenAsync(TimeSpan? timeout = null)
    {
        if (_factory is null) return;
        var queue = Services.GetRequiredService<EventQueue>();
        var until = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(15));
        while (DateTime.UtcNow < until && (queue.Count > 0 || Measured("events_written") < Measured("events_accepted")))
            await Task.Delay(50);
    }

    public async Task StopServiceAsync()
    {
        if (_factory is null) return;
        await _factory.DisposeAsync();
        Stopped = true;
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var r in Responses) r.Dispose();
        _listener?.Dispose();
        if (_factory is not null && !Stopped) await _factory.DisposeAsync();
    }

    private sealed class PeerAddress : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                context.Connection.RemoteIpAddress ??= IPAddress.Loopback;
                return nextMiddleware(context);
            });
            next(app);
        };
    }
}
