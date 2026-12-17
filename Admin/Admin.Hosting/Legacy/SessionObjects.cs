using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;

namespace Admin.Hosting.Legacy;

/// <summary>
/// <c>Session["key"]</c> for the legacy controllers. The old sites kept whole product lists in InProc session state;
/// ASP.NET Core session keeps bytes, so the objects stay in server memory under the session's id with a sliding
/// expiration, as InProc did.
/// </summary>
public sealed class SessionObjects(ISession session, IMemoryCache cache, TimeSpan idle)
{
    private const string Marker = "admin.session";

    public object? this[string key]
    {
        get
        {
            ArgumentNullException.ThrowIfNull(key);
            return cache.TryGetValue(CacheKey(key), out var value) ? value : null;
        }

        set
        {
            ArgumentNullException.ThrowIfNull(key);

            // The session cookie is issued only once something is stored in the session itself.
            session.SetString(Marker, "1");
            if (value is null)
            {
                cache.Remove(CacheKey(key));
                return;
            }

            cache.Set(CacheKey(key), value, new MemoryCacheEntryOptions { SlidingExpiration = idle });
        }
    }

    private string CacheKey(string key) => $"session:{session.Id}:{key}";
}
