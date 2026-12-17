using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Admin.Hosting.Legacy;

/// <summary>Base of the ported controllers: MVC 5's object <c>Session</c>, the rest is ASP.NET Core's Controller.</summary>
public abstract class LegacyController : Controller
{
    private SessionObjects? session;

    public SessionObjects Session => session ??= new SessionObjects(
        HttpContext.Session,
        HttpContext.RequestServices.GetRequiredService<IMemoryCache>(),
        TimeSpan.FromMinutes(HttpContext.RequestServices.GetRequiredService<IOptions<AdminHostOptions>>().Value.SessionIdleMinutes));
}
