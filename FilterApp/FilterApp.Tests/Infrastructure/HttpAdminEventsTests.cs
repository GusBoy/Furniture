using System.Collections.Concurrent;
using System.Net;
using FilterApp.Application.Stores;
using FilterApp.Infrastructure.Analytics;
using FilterApp.Tests.Fakes;
using FurnitureCommon.Filters;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;

namespace FilterApp.Tests.Infrastructure;

/// <summary>
/// The admin events leave the app for POST /a in the background (openspec filter-analytics, decision 23 and task 5.4.0):
/// the use cases never wait, a slow or broken ingest only loses events, and the bodies are the legacy app's.
/// </summary>
public sealed class HttpAdminEventsTests : IAsyncDisposable
{
    private const string Key = "server-key-0123456789";

    private static readonly StoreRecord Record =
        new(StoreHash.Parse("abc123"), "client", "token", "42", "owner@example.com");

    private readonly CaptureHandler handler = new();
    private readonly InMemorySettingsStore settings = new();
    private readonly FakeStoreDomains domains = new();
    private HttpAdminEvents? events;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("https://ingest.test/e", Key, "https://ingest.test/a")]
    [InlineData("https://ingest.test/x/e", Key, "https://ingest.test/x/a")]
    [InlineData("http://ingest.test/e", Key, null)]
    [InlineData("https://ingest.test/events", Key, null)]
    [InlineData("https://ingest.test/e?k=1", Key, null)]
    [InlineData("https://ingest.test/e", "short", null)]
    [InlineData("", Key, null)]
    public void The_admin_address_is_the_ingest_address_with_a_in_place_of_e(string endpoint, string key, string? expected)
    {
        var options = new AnalyticsOptions { Endpoint = endpoint, AdminKey = key };

        Assert.Equal(expected, options.AdminUrl?.ToString());
        Assert.Equal(expected is not null, options.IsConfigured);
    }

    [Fact]
    public async Task Opening_posts_two_events_with_the_server_key_and_the_store()
    {
        settings.Put("abc123", FilterSettings.ForNewStore("abc123"));
        var sut = await StartAsync();

        sut.Opened(Record, "77", settingsReady: true);
        var sent = await handler.WaitForAsync(2);

        Assert.All(sent, r => Assert.Equal("https://ingest.test/a", r.Url));
        Assert.All(sent, r => Assert.Equal("Bearer " + Key, r.Authorization));
        Assert.Equal(["app_opened", "settings_viewed"], sent.Select(r => (string?)r.Body["name"]));
        Assert.All(sent, r => Assert.Equal("abc123", (string?)r.Body["store"]));
        Assert.All(sent, r => Assert.Equal("77", (string?)r.Body["user"]));
        Assert.Equal("https://shop.example.com", (string?)sent[0].Body["shop"]!["domain"]);
        Assert.Equal("counts", (string?)sent[0].Body["shop"]!["mode"]);
    }

    [Fact]
    public async Task Saved_snapshots_leave_without_token_fields_and_report_a_mode_change()
    {
        var before = FilterSettings.ForNewStore("abc123");
        before.StorefrontToken = "secret-token";
        var after = FilterSettings.ForNewStore("abc123");
        after.StorefrontToken = "secret-token";
        after.AnalyticsMode = AnalyticsModes.Full;
        settings.Put("abc123", after);
        var sut = await StartAsync();

        sut.Saved(Record, "77", before, after);
        var sent = await handler.WaitForAsync(2);

        Assert.Equal(["settings_saved", "analytics_mode_changed"], sent.Select(r => (string?)r.Body["name"]));
        Assert.DoesNotContain("secret-token", sent[0].Raw, StringComparison.Ordinal);
        Assert.DoesNotContain("StorefrontToken", sent[0].Raw, StringComparison.Ordinal);
        Assert.Equal("full", (string?)sent[1].Body["props"]!["to"]);
    }

    [Fact]
    public async Task A_console_mode_change_goes_without_a_user_and_with_the_new_mode_and_sample_in_shop()
    {
        var current = FilterSettings.ForNewStore("abc123");
        current.ApplyAnalyticsMode("full");
        current.AnalyticsSample = 0.5;
        settings.Put("abc123", current);
        var sut = await StartAsync();

        sut.ModeChanged(Record, "counts", "full", "console");
        var sent = await handler.WaitForAsync(1);

        Assert.Equal("analytics_mode_changed", (string?)sent[0].Body["name"]);
        Assert.Null(sent[0].Body["user"]);
        Assert.Equal("counts", (string?)sent[0].Body["props"]!["from"]);
        Assert.Equal("full", (string?)sent[0].Body["props"]!["to"]);
        Assert.Equal("console", (string?)sent[0].Body["props"]!["by"]);
        Assert.Equal("full", (string?)sent[0].Body["shop"]!["mode"]);
        Assert.Equal(0.5, (double?)sent[0].Body["shop"]!["sample"]);
    }

    [Fact]
    public async Task The_snapshot_is_taken_when_the_event_is_reported()
    {
        var after = FilterSettings.ForNewStore("abc123");
        after.SortingValue = "price_asc";
        handler.Hold = true;
        var sut = await StartAsync();

        sut.Saved(Record, "77", null, after);
        after.SortingValue = "changed later";
        handler.Hold = false;
        var sent = await handler.WaitForAsync(1);

        Assert.Equal("price_asc", (string?)sent[0].Body["after"]!["SortingValue"]);
    }

    [Fact]
    public async Task Uninstall_posts_without_a_shop()
    {
        var sut = await StartAsync();

        sut.Uninstalled(StoreHash.Parse("abc123"));
        var sent = await handler.WaitForAsync(1);

        Assert.Equal("app_uninstalled", (string?)sent[0].Body["name"]);
        Assert.Null(sent[0].Body["shop"]);
    }

    [Fact]
    public async Task Without_a_domain_the_event_still_goes()
    {
        domains.Fail = true;
        var sut = await StartAsync();

        sut.TokenProblem(Record, "missing_scope");
        var sent = await handler.WaitForAsync(1);

        Assert.Equal("token_problem", (string?)sent[0].Body["name"]);
        Assert.Null(sent[0].Body["shop"]);
    }

    [Fact]
    public async Task A_broken_ingest_loses_that_event_and_the_next_one_still_goes()
    {
        handler.FailNext = 1;
        var sut = await StartAsync();

        sut.LeftUnsaved(Record, "77");
        sut.SaveFailed(Record, "77", "synonyms");
        var sent = await handler.WaitForAsync(1);

        Assert.Equal("settings_save_failed", (string?)sent[0].Body["name"]);
    }

    [Fact]
    public async Task A_hanging_ingest_times_out_and_the_next_event_still_goes()
    {
        handler.HangNext = 1;
        var sut = await StartAsync(timeout: TimeSpan.FromMilliseconds(200));

        sut.Installed(Record);
        sut.Uninstalled(Record.Store);
        var sent = await handler.WaitForAsync(1);

        Assert.Equal("app_uninstalled", (string?)sent[0].Body["name"]);
    }

    [Fact]
    public async Task Reporting_never_waits_even_when_the_queue_is_full()
    {
        handler.Hold = true;
        var sut = await StartAsync(capacity: 2);

        var started = TimeProvider.System.GetTimestamp();
        for (var i = 0; i < 50; i++)
        {
            sut.LeftUnsaved(Record, "77");
        }

        Assert.True(TimeProvider.System.GetElapsedTime(started) < TimeSpan.FromMilliseconds(100));
        Assert.True(sut.Dropped >= 47, $"dropped {sut.Dropped}");
    }

    private async Task<HttpAdminEvents> StartAsync(TimeSpan? timeout = null, int capacity = 100)
    {
        var options = Options.Create(new AnalyticsOptions
        {
            Endpoint = "https://ingest.test/e",
            AdminKey = Key,
            QueueCapacity = capacity,
            TimeoutMilliseconds = (int)(timeout ?? TimeSpan.FromSeconds(2)).TotalMilliseconds,
        });
        events = new HttpAdminEvents(new HttpClient(handler), domains, settings, options, NullLogger<HttpAdminEvents>.Instance);
        await events.StartAsync(Ct);
        return events;
    }

    public async ValueTask DisposeAsync()
    {
        handler.Hold = false;
        if (events is not null)
        {
            await events.StopAsync(CancellationToken.None);
            events.Dispose();
        }

        handler.Dispose();
    }

    private sealed class FakeStoreDomains : IStoreDomains
    {
        public bool Fail { get; set; }

        public Task<string?> DomainOfAsync(StoreRecord store, CancellationToken cancellationToken) =>
            Task.FromResult(Fail ? null : "https://shop.example.com");
    }

    private sealed record Sent(string Url, string? Authorization, string Raw, JObject Body);

    private sealed class CaptureHandler : HttpMessageHandler
    {
        private readonly ConcurrentQueue<Sent> sent = new();

        public volatile bool Hold;

        public int FailNext;

        public int HangNext;

        public async Task<List<Sent>> WaitForAsync(int count)
        {
            var deadline = TimeProvider.System.GetTimestamp();
            while (sent.Count < count && TimeProvider.System.GetElapsedTime(deadline) < TimeSpan.FromSeconds(10))
            {
                await Task.Delay(20, TestContext.Current.CancellationToken);
            }

            await Task.Delay(100, TestContext.Current.CancellationToken); // anything extra arrives too
            return [.. sent];
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            while (Hold)
            {
                await Task.Delay(10, cancellationToken);
            }

            if (Interlocked.Decrement(ref HangNext) >= 0)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            if (Interlocked.Decrement(ref FailNext) >= 0)
            {
                throw new HttpRequestException("ingest down");
            }

            var raw = await request.Content!.ReadAsStringAsync(cancellationToken);
            sent.Enqueue(new Sent(request.RequestUri!.ToString(), request.Headers.Authorization?.ToString(), raw, JObject.Parse(raw)));
            return new HttpResponseMessage(HttpStatusCode.Accepted);
        }
    }
}
