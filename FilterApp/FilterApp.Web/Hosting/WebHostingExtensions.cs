using System.Text;
using FilterApp.Application;
using FilterApp.Web.Analytics;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace FilterApp.Web.Hosting;

/// <summary>Web-only services and the request pipeline, kept out of Program so the order is reviewed in one place.</summary>
public static class WebHostingExtensions
{
    /// <summary>
    /// The app runs inside the BigCommerce control panel (a third-party iframe), so every cookie it relies on is
    /// SameSite=None; Secure; Partitioned (CHIPS), and named with the __Host- prefix (no Domain, Path=/).
    /// </summary>
    public static IServiceCollection AddFilterAppWeb(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(o =>
            {
                ConfigureIframeCookie(o.Cookie, "__Host-filterapp");
                o.ExpireTimeSpan = TimeSpan.FromHours(2);
                o.SlidingExpiration = false;
                o.Events.OnRedirectToLogin = context => WriteTextAsync(context.Response, StatusCodes.Status401Unauthorized, AppMessages.OpenFromControlPanel);
                o.Events.OnRedirectToAccessDenied = context => WriteTextAsync(context.Response, StatusCodes.Status403Forbidden, AppMessages.OpenFromControlPanel);
            });
        services.AddAuthorization();

        services.AddAntiforgery(o =>
        {
            ConfigureIframeCookie(o.Cookie, "__Host-filterapp-af");
            // The page must load in the control panel's iframe; framing is limited by CSP frame-ancestors instead.
            o.SuppressXFrameOptionsHeader = true;
        });
        services.Configure<CookieTempDataProviderOptions>(o =>
        {
            ConfigureIframeCookie(o.Cookie, "__Host-filterapp-td");
            o.Cookie.IsEssential = true;
        });

        var dataProtection = services.AddDataProtection().SetApplicationName("FilterApp");
        var keysPath = configuration["DataProtection:KeysPath"];
        if (!string.IsNullOrWhiteSpace(keysPath))
        {
            // Keys must outlive a restart and be shared by every instance, or sessions and form tokens break on deploy.
            dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));
        }

        services.AddOwnerAnalytics(configuration);
        services.AddModeRequests(configuration);

        services.Configure<ForwardedHeadersOptions>(o =>
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);

        return services;
    }

    public static WebApplication UseFilterAppPipeline(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/home/error");
            app.UseHsts();
        }

        app.UseForwardedHeaders();
        app.UseHttpsRedirection();
        app.Use(static (context, next) =>
        {
            var headers = context.Response.Headers;
            headers.ContentSecurityPolicy = "frame-ancestors https://*.bigcommerce.com https://*.mybigcommerce.com";
            headers.XContentTypeOptions = "nosniff";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            return next(context);
        });
        app.UseStaticFiles();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapHealthChecks("/health");
        app.MapHealthChecks("/health/live", new() { Predicate = static _ => false });
        app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
        return app;
    }

    private static void ConfigureIframeCookie(CookieBuilder cookie, string name)
    {
        cookie.Name = name;
        cookie.Path = "/";
        cookie.HttpOnly = true;
        cookie.SameSite = SameSiteMode.None;
        cookie.SecurePolicy = CookieSecurePolicy.Always;
        cookie.Extensions.Add("Partitioned");
    }

    private static Task WriteTextAsync(HttpResponse response, int status, string text)
    {
        response.StatusCode = status;
        response.ContentType = "text/plain; charset=utf-8";
        return response.WriteAsync(text, Encoding.UTF8);
    }
}
