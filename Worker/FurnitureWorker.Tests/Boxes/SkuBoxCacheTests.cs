using FurnitureWorker.Application.Boxes;
using FurnitureWorker.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace FurnitureWorker.Tests.Boxes;

public sealed class SkuBoxCacheTests
{
    private readonly InMemorySkuBoxSource source = new();

    private SkuBoxCache Cache() => new(source, NullLogger<SkuBoxCache>.Instance);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public void Before_the_first_load_nothing_is_found()
    {
        var cache = Cache();

        Assert.False(cache.IsLoaded);
        Assert.Equal(0, cache.Count);
        Assert.Empty(cache.Find(["A1"]));
    }

    [Fact]
    public async Task Finds_the_boxes_of_the_given_skus_exactly_in_cache_order()
    {
        source.Rows.AddRange([new SkuBox("B2", "Sofas", "[2]", 0), new SkuBox("A1", "Beds", "[1]", 1), new SkuBox("a1", "Beds", "[9]", 0)]);
        var cache = Cache();

        Assert.True(await cache.ReloadAsync(Ct));

        Assert.True(cache.IsLoaded);
        Assert.Equal(3, cache.Count);
        Assert.Equal(["B2", "A1"], cache.Find(["A1", "B2", "C3"]).Select(b => b.ComplexSku));
        Assert.Empty(cache.Find([]));
    }

    [Fact]
    public async Task A_failed_reload_keeps_the_last_list()
    {
        source.Rows.Add(new SkuBox("A1", "Beds", "[1]", 1));
        var cache = Cache();
        await cache.ReloadAsync(Ct);

        source.Failure = new InvalidOperationException("db down");
        Assert.False(await cache.ReloadAsync(Ct));

        Assert.Single(cache.Find(["A1"]));
    }

    [Fact]
    public async Task A_reload_replaces_the_list()
    {
        source.Rows.Add(new SkuBox("A1", "Beds", "[1]", 1));
        var cache = Cache();
        await cache.ReloadAsync(Ct);

        source.Rows.Clear();
        source.Rows.Add(new SkuBox("B2", "Sofas", "[2]", 0));
        await cache.ReloadAsync(Ct);

        Assert.Empty(cache.Find(["A1"]));
        Assert.Single(cache.Find(["B2"]));
    }

    [Fact]
    public async Task Cancellation_is_not_swallowed()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Cache().ReloadAsync(cts.Token));
    }
}
