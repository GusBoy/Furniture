using Admin.Hosting.Legacy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Time.Testing;

namespace Admin.Tests.Hosting;

public sealed class LegacyShimTests
{
    [Fact]
    public void Session_objects_are_kept_per_session()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var first = new SessionObjects(new FakeSession("a"), cache, TimeSpan.FromMinutes(20));
        var second = new SessionObjects(new FakeSession("b"), cache, TimeSpan.FromMinutes(20));
        var list = new List<int> { 1, 2, 3 };

        first["ProductInventoryListAll"] = list;

        Assert.Same(list, first["ProductInventoryListAll"]);
        Assert.Null(second["ProductInventoryListAll"]);
    }

    [Fact]
    public void Setting_null_removes_the_object()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var session = new SessionObjects(new FakeSession("a"), cache, TimeSpan.FromMinutes(20));
        session["x"] = "value";

        session["x"] = null;

        Assert.Null(session["x"]);
    }

    [Fact]
    public void Storing_an_object_starts_the_session_so_its_cookie_is_sent()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var fake = new FakeSession("a");

        new SessionObjects(fake, cache, TimeSpan.FromMinutes(20))["x"] = 1;

        Assert.NotEmpty(fake.Keys);
    }

    [Fact]
    public void Session_objects_expire_after_the_idle_time()
    {
        var time = new FakeTimeProvider();
        using var timed = new MemoryCache(new MemoryCacheOptions { Clock = new TimeProviderClock(time) });
        var session = new SessionObjects(new FakeSession("a"), timed, TimeSpan.FromMinutes(20));
        session["x"] = 1;

        time.Advance(TimeSpan.FromMinutes(19));
        Assert.Equal(1, session["x"]);
        time.Advance(TimeSpan.FromMinutes(21));
        Assert.Null(session["x"]);
    }

    [Fact]
    public void Legacy_paths_resolve_under_the_old_site_folder()
    {
        var root = Path.GetTempPath();
        LegacyPaths.Set(root);
        try
        {
            Assert.Equal(Path.Combine(Path.GetFullPath(root), "App_Data", "Stock"), LegacyPaths.Combine("App_Data", "Stock"));
        }
        finally
        {
            LegacyPaths.Set(null);
        }

        Assert.Equal(AppContext.BaseDirectory, LegacyPaths.ContentRoot);
    }

#pragma warning disable CS0618 // ISystemClock is what MemoryCacheOptions takes.
    private sealed class TimeProviderClock(TimeProvider time) : Microsoft.Extensions.Internal.ISystemClock
    {
        public DateTimeOffset UtcNow => time.GetUtcNow();
    }
#pragma warning restore CS0618

    private sealed class FakeSession(string id) : ISession
    {
        private readonly Dictionary<string, byte[]> values = [];

        public bool IsAvailable => true;

        public string Id => id;

        public IEnumerable<string> Keys => values.Keys;

        public void Clear() => values.Clear();

        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public void Remove(string key) => values.Remove(key);

        public void Set(string key, byte[] value) => values[key] = value;

        public bool TryGetValue(string key, out byte[] value) => values.TryGetValue(key, out value!);
    }
}
