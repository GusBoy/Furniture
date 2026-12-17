using Microsoft.Extensions.Time.Testing;
using OrangeFilters.Analytics.Ingest;
using OrangeFilters.Analytics.Stores;
using OrangeFilters.Analytics.Writing;
using Xunit;

namespace OrangeFilters.Analytics.Tests;

public sealed class MaskingTests
{
    [Theory]
    [InlineData("john@example.com sofa 1234567", "[email] sofa [number]")]
    [InlineData("  sofa   12345 ", "sofa 12345")]
    [InlineData("call 555-123-4567", "call [number]")]
    public void Masks_emails_and_long_numbers(string input, string expected) => Assert.Equal(expected, Masking.MaskTerm(input, 100));

    [Fact]
    public void Cuts_to_the_limit() => Assert.Equal(100, Masking.MaskTerm(new string('x', 150), 100).Length);
}

public sealed class UserAgentTests
{
    private const string Phone = "Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Mobile/15E148 Safari/604.1";
    private const string Tablet = "Mozilla/5.0 (iPad; CPU OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Mobile/15E148 Safari/604.1";
    private const string AndroidTablet = "Mozilla/5.0 (Linux; Android 14; SM-X710) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36";
    private const string Desktop = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36";

    [Theory]
    [InlineData(Phone, Device.Mobile)]
    [InlineData(Tablet, Device.Tablet)]
    [InlineData(AndroidTablet, Device.Tablet)]
    [InlineData(Desktop, Device.Desktop)]
    [InlineData(null, Device.Desktop)]
    public void Device_class(string? userAgent, Device expected) => Assert.Equal(expected, UserAgents.DeviceOf(userAgent));

    [Theory]
    [InlineData("Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)")]
    [InlineData("Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) HeadlessChrome/131.0 Safari/537.36")]
    [InlineData("python-requests/2.32")]
    [InlineData("")]
    public void Bots_are_recognised(string userAgent) => Assert.True(UserAgents.IsBot(userAgent));

    [Fact]
    public void People_are_not_bots() => Assert.False(UserAgents.IsBot(Desktop));
}

public sealed class OriginPolicyTests
{
    private static readonly StoreInfo Store = new(7, "https://orange5.com", "abc123", "k", StoreMode.Counts, 1, "UTC");

    [Theory]
    [InlineData("https://orange5.com", true)]
    [InlineData("https://www.orange5.com", true)]
    [InlineData("https://ORANGE5.com", true)]
    [InlineData("https://store-abc123.mybigcommerce.com", true)]
    [InlineData("https://store-zzz.mybigcommerce.com", false)]
    [InlineData("https://orange5.com.evil.example", false)]
    [InlineData("http://orange5.com", false)]
    [InlineData("https://example.com", false)]
    [InlineData(null, false)]
    public void Only_the_stores_own_origin(string? origin, bool allowed) => Assert.Equal(allowed, OriginPolicy.Allows(origin, Store));
}

public sealed class BidCacheTests
{
    [Fact]
    public void Same_batch_is_seen_once_per_hour()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.Parse("2027-01-25T10:00:00Z", System.Globalization.CultureInfo.InvariantCulture));
        var cache = new BidCache(clock, TimeSpan.FromHours(1));
        var bid = Guid.CreateVersion7();
        Assert.True(cache.FirstTime(bid));
        Assert.False(cache.FirstTime(bid));
        clock.Advance(TimeSpan.FromMinutes(61));
        Assert.True(cache.FirstTime(bid));
    }
}

public sealed class EventQueueTests
{
    [Fact]
    public void A_full_queue_drops_new_events_and_counts_them()
    {
        using var metrics = new AnalyticsMetrics();
        var queue = new EventQueue(3, metrics);
        for (var i = 0; i < 5; i++) queue.Enqueue(EventRowTests.Row(i));
        Assert.Equal(3, queue.Count);
        Assert.Equal(2, queue.Dropped);
    }
}

public sealed class EventRowTests
{
    internal static EventRow Row(int seq) => new()
    {
        StoreId = 7, ReceivedAt = DateTimeOffset.UnixEpoch, PageViewId = Guid.Empty, Seq = seq, Name = "facet_more",
        PageType = 1, Device = (short)Device.Desktop, ClientVersion = "1", Props = "{}",
    };

    [Fact]
    public void Counts_mode_never_keeps_visitor_ids()
    {
        var parsed = new BatchParser(TrackingPlan.Load()).Parse(System.Text.Encoding.UTF8.GetBytes(
            """{"sv":1,"k":"k","pv":"0190d5a4-1111-7000-8000-000000000001","bid":"0190d5a4-2222-7000-8000-000000000002","vid":"0190d5a4-3333-4000-8000-000000000003","sid":"0190d5a4-4444-4000-8000-000000000004","e":[{"n":"filter_apply","t":1800000000000,"q":1,"pt":"category","v":"1","f":"Color","val":"Grey","after":3,"via":"box","before":9}]}"""));
        var counts = new StoreInfo(7, "https://orange5.com", null, "k", StoreMode.Counts, 1, "UTC");
        var full = counts with { Mode = StoreMode.Full };
        var now = DateTimeOffset.Parse("2027-01-25T10:00:00Z", System.Globalization.CultureInfo.InvariantCulture);

        var row = Assert.Single(EventRows.From(parsed.Batch!, counts, Device.Mobile, now));
        Assert.Null(row.VisitorId);
        Assert.Null(row.SessionId);
        Assert.Equal("Color", row.Facet);
        Assert.Equal("Grey", row.Value);
        Assert.Equal(3, row.AfterCount);
        Assert.Equal(1, row.PageType);
        Assert.Equal((short)Device.Mobile, row.Device);
        Assert.Contains("\"before\":9", row.Props, StringComparison.Ordinal);
        Assert.DoesNotContain("Grey", row.Props, StringComparison.Ordinal);

        var withIds = Assert.Single(EventRows.From(parsed.Batch!, full, Device.Mobile, now));
        Assert.NotNull(withIds.VisitorId);
        Assert.NotNull(withIds.SessionId);
    }

    [Fact]
    public void Client_time_far_from_now_is_not_kept()
    {
        var parsed = new BatchParser(TrackingPlan.Load()).Parse(System.Text.Encoding.UTF8.GetBytes(
            """{"sv":1,"k":"k","pv":"0190d5a4-1111-7000-8000-000000000001","bid":"0190d5a4-2222-7000-8000-000000000002","e":[{"n":"facet_more","t":1,"q":1,"pt":"search","v":"1","f":"Color"}]}"""));
        var store = new StoreInfo(7, "https://orange5.com", null, "k", StoreMode.Counts, 1, "UTC");
        var row = Assert.Single(EventRows.From(parsed.Batch!, store, Device.Desktop, DateTimeOffset.UtcNow));
        Assert.Null(row.ClientAt);
        Assert.Equal(2, row.PageType);
    }
}
