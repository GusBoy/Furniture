using System.Globalization;
using Admin.Auth;
using Admin.Hosting.Account;
using Admin.Hosting.Health;
using Admin.Hosting.Legacy;
using Admin.Hosting.Security;
using Furniture.LegacyConfig;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Serialization;
using NLog.Web;

namespace Admin.Hosting;

/// <summary>The setup both admin hosts share (see <see cref="AdminApp"/>).</summary>
public static class AdminHosting
{
    public static WebApplicationBuilder AddAdminHost(this WebApplicationBuilder builder, AdminApp app)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(app);
        var services = builder.Services;
        builder.Host.UseNLog();

        services.AddOptions<AdminHostOptions>()
            .Bind(builder.Configuration.GetSection(AdminHostOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        var options = builder.Configuration.GetSection(AdminHostOptions.Section).Get<AdminHostOptions>() ?? new AdminHostOptions();
        var legacyPath = string.IsNullOrWhiteSpace(options.LegacyConfigPath)
            ? LegacyConfigDocument.DefaultPath(app.LegacyUi.GetName().Name + ".Web.dll.config")
            : Path.GetFullPath(options.LegacyConfigPath, builder.Environment.ContentRootPath);
        if (!string.IsNullOrWhiteSpace(options.LegacyConfigPath))
        {
            // The legacy code reads ConfigurationManager.AppSettings; point it at the chosen file. This works only before
            // the first read in the process, which is why it is done here, before anything else runs.
            AppDomain.CurrentDomain.SetData("APP_CONFIG_FILE", legacyPath);
        }

        LegacyPaths.Set(options.LegacyContentRoot);

        services.AddSingleton(app);
        services.AddSingleton(new AdminLegacyConfig(legacyPath));
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ICredentialSource>(new FileCredentialSource(legacyPath));
        services.AddSingleton(sp => new LoginThrottle(sp.GetRequiredService<TimeProvider>()));
        services.AddSingleton<AdminLogin>();
        services.AddHostedService<LegacyConfigGate>();

        var dataProtection = services.AddDataProtection().SetApplicationName("Furniture.Admin." + app.Name);
        if (!string.IsNullOrWhiteSpace(options.DataProtectionKeysPath))
        {
            dataProtection.PersistKeysToFileSystem(new DirectoryInfo(options.DataProtectionKeysPath));
        }

        var secure = options.RequireHttps ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
        var prefix = options.RequireHttps ? "__Host-" : string.Empty;
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(cookie =>
            {
                cookie.Cookie.Name = prefix + app.Name.ToLowerInvariant() + ".auth";
                cookie.Cookie.HttpOnly = true;
                cookie.Cookie.SecurePolicy = secure;
                cookie.Cookie.SameSite = SameSiteMode.Lax;
                cookie.LoginPath = "/Account/Login";
                cookie.LogoutPath = "/Account/Logout";
                cookie.AccessDeniedPath = "/Account/Login";
                cookie.SlidingExpiration = true;
            });

        // Every page needs a signed-in user, as [Authorize] on every old controller did; the sign-in page and the health
        // checks opt out.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        services.AddAntiforgery(antiforgery =>
        {
            antiforgery.Cookie.Name = prefix + app.Name.ToLowerInvariant() + ".xsrf";
            antiforgery.Cookie.SecurePolicy = secure;
            antiforgery.Cookie.SameSite = SameSiteMode.Strict;
        });

        services.AddMemoryCache();
        services.AddDistributedMemoryCache();
        services.AddSession(session =>
        {
            session.Cookie.Name = prefix + app.Name.ToLowerInvariant() + ".session";
            session.Cookie.HttpOnly = true;
            session.Cookie.IsEssential = true;
            session.Cookie.SecurePolicy = secure;
            session.Cookie.SameSite = SameSiteMode.Lax;
            session.IdleTimeout = TimeSpan.FromMinutes(options.SessionIdleMinutes);
        });

        // MVC5 kept the "Async" ending in action names (/Home/EntitySeriesAsync); ASP.NET Core drops it by default.
        services.AddControllersWithViews(mvc => mvc.SuppressAsyncSuffixInActionNames = false)
            .AddApplicationPart(typeof(AccountController).Assembly)
            .AddApplicationPart(app.LegacyUi)
            .AddNewtonsoftJson(json => json.SerializerSettings.ContractResolver = new DefaultContractResolver());

        services.AddHealthChecks().AddCheck<LegacyDatabaseHealthCheck>("database", tags: ["ready"]);

        if (options.RequireHttps)
        {
            services.AddHsts(hsts => hsts.MaxAge = TimeSpan.FromDays(180));

            // The redirect needs to know the https port. IIS (ANCM_HTTPS_PORT) or HTTPS_PORT/HTTPS_PORTS give it when set;
            // otherwise 443, so the redirect never silently turns off (it does when no port can be found).
            var configuration = builder.Configuration;
            services.AddHttpsRedirection(redirect => redirect.HttpsPort = HttpsPort(configuration));
        }

        return builder;
    }

    internal static int HttpsPort(IConfiguration configuration)
    {
        foreach (var key in new[] { "HTTPS_PORT", "ANCM_HTTPS_PORT", "HTTPS_PORTS" })
        {
            var first = configuration[key]?.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
            if (int.TryParse(first, NumberStyles.None, CultureInfo.InvariantCulture, out var port) && port is > 0 and <= 65535)
            {
                return port;
            }
        }

        return 443;
    }

    public static WebApplication UseAdminHost(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var options = app.Services.GetRequiredService<IOptions<AdminHostOptions>>().Value;

        if (app.Environment.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
        else
        {
            // The old sites showed the full error page with the stack (customErrors Off); the new ones log it and say less.
            app.UseExceptionHandler(error => error.Run(context =>
            {
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                context.Response.ContentType = "text/plain; charset=utf-8";
                return context.Response.WriteAsync("There is an error. It has been logged.");
            }));
            if (options.RequireHttps)
            {
                app.UseHsts();
            }
        }

        if (options.RequireHttps)
        {
            app.UseHttpsRedirection();
        }

        app.UseMiddleware<SecurityHeaders>();
        app.UseStaticFiles();
        app.UseRouting();
        app.UseMiddleware<SameOriginPosts>();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseSession();

        app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") }).AllowAnonymous();
        app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
        return app;
    }
}
