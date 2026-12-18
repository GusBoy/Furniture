using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using OrangeFilters.Analytics.Reports;
using OrangeFilters.ConsoleApp.Accounts;
using OrangeFilters.ConsoleApp.Clients;
using OrangeFilters.ConsoleApp.Data;

namespace OrangeFilters.ConsoleApp;

// an ordinary internal Program, not top-level statements: .NET 10 makes a top-level Program public, and the specs project sees both
// the console's and the ingest's
internal static class Program
{
    /// <summary>No inline script or style anywhere, no frames, forms only to the console itself.</summary>
    public const string ContentSecurityPolicy = "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; " +
        "frame-ancestors 'none'; form-action 'self'; base-uri 'none'; object-src 'none'";

    public static async Task<int> Main(string[] args)
    {
        // `create-admin <name>`: the only way to make an account (design, decision 13)
        if (args.Length > 0 && args[0] == "create-admin")
        {
            if (args.Length < 2)
            {
                await Console.Out.WriteLineAsync("Использование: create-admin <имя> [--ConnectionStrings:AnalyticsConsole=…]").ConfigureAwait(false);
                return 2;
            }
            var cli = WebApplication.CreateBuilder(args.Length > 2 ? args[2..] : []);
            AddServices(cli);
            await using var host = cli.Build();
            await using var scope = host.Services.CreateAsyncScope();
            var command = new AdminCommand(scope.ServiceProvider.GetRequiredService<AdminAccounts>(), Console.In, Console.Out, AdminCommand.ReadSecret);
            return await command.RunAsync(args.Length > 1 ? [args[1]] : []).ConfigureAwait(false);
        }

        var builder = WebApplication.CreateBuilder(args);
        AddServices(builder);
        var app = builder.Build();
        UseConsole(app);
        await app.RunAsync().ConfigureAwait(false);
        return 0;
    }

    /// <summary>The analytics_read pool the screens share.</summary>
    private const string ReadSource = "analytics-read";

    private static void AddServices(WebApplicationBuilder builder)
    {
        var config = builder.Configuration;
        // two logins (design, decision 26): Identity and the audit log as a member of analytics_admin, the reports as analytics_read
        builder.Services.AddSingleton(_ => new ConsoleDataSource(NpgsqlDataSource.Create(config.GetConnectionString("AnalyticsConsole")
            ?? throw new InvalidOperationException("ConnectionStrings:AnalyticsConsole is not set"))));
        builder.Services.AddKeyedSingleton(ReadSource, (_, _) => NpgsqlDataSource.Create(config.GetConnectionString("AnalyticsRead")
            ?? throw new InvalidOperationException("ConnectionStrings:AnalyticsRead is not set")));
        builder.Services.AddSingleton(sp => new ReportQueries(sp.GetRequiredKeyedService<NpgsqlDataSource>(ReadSource)));
        builder.Services.AddSingleton(sp => new ClientQueries(sp.GetRequiredKeyedService<NpgsqlDataSource>(ReadSource)));
        // the owner's e-mail from filters.store in the same PostgreSQL, on the console's own login as filters_contacts (decision 36)
        builder.Services.TryAddSingleton(sp => new FilterStoreContacts(sp.GetRequiredService<ConsoleDataSource>().Source));
        builder.Services.TryAddSingleton<IStoreContacts>(sp => sp.GetRequiredService<FilterStoreContacts>());
        builder.Services.AddDbContext<ConsoleIdentityDb>((sp, o) => o.UseNpgsql(sp.GetRequiredService<ConsoleDataSource>().Source));
        builder.Services.TryAddSingleton(TimeProvider.System);

        builder.Services.AddIdentity<IdentityUser, IdentityRole>(o =>
            {
                o.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                o.Lockout.AllowedForNewUsers = true;
                // length over character classes (NIST SP 800-63B)
                o.Password.RequiredLength = 12;
                o.Password.RequireDigit = false;
                o.Password.RequireLowercase = false;
                o.Password.RequireUppercase = false;
                o.Password.RequireNonAlphanumeric = false;
                o.Password.RequiredUniqueChars = 4;
                o.SignIn.RequireConfirmedAccount = false;
            })
            .AddEntityFrameworkStores<ConsoleIdentityDb>()
            .AddDefaultTokenProviders();
        builder.Services.ConfigureApplicationCookie(o =>
        {
            o.Cookie.Name = "of.console";
            o.LoginPath = "/account/login";
            o.LogoutPath = "/account/logout";
            o.AccessDeniedPath = "/account/denied";
            o.ExpireTimeSpan = TimeSpan.FromHours(8);
            o.SlidingExpiration = true;
            // Identity has its own events here (the security stamp check): add to them, do not replace them
            o.Events.OnSigningIn = FreshSignIn.StampAsync;
            Harden(o.Cookie);
        });
        builder.Services.Configure<Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions>(IdentityConstants.TwoFactorUserIdScheme, o =>
        {
            o.Cookie.Name = "of.console.2fa";
            o.ExpireTimeSpan = TimeSpan.FromMinutes(5);
            Harden(o.Cookie);
        });
        builder.Services.AddAntiforgery(o =>
        {
            o.Cookie.Name = "of.antiforgery";
            Harden(o.Cookie);
            o.SuppressXFrameOptionsHeader = true; // DENY is set for every answer below
        });
        builder.Services.AddAuthorizationBuilder().SetFallbackPolicy(
            new AuthorizationPolicyBuilder().RequireAuthenticatedUser().RequireRole(AdminAccounts.AdminRole).Build());
        var keys = config["Console:DataProtectionKeys"];
        var protection = builder.Services.AddDataProtection().SetApplicationName("OrangeFilters.Console");
        if (!string.IsNullOrEmpty(keys)) protection.PersistKeysToFileSystem(new DirectoryInfo(keys));
        builder.Services.AddRouting(o => o.LowercaseUrls = true);
        builder.Services.AddRazorPages();
        builder.Services.AddScoped<AdminAccounts>();
        builder.Services.AddScoped<AuditLog>();
        builder.Services.AddScoped<StoreData>();
        builder.Services.AddScoped<ClientNotes>();
        builder.Services.AddScoped<ModeRequests>();
builder.Services.AddScoped<ClientProfiles>();
        builder.Services.AddHsts(o => o.MaxAge = TimeSpan.FromDays(365));
    }

    private static void Harden(CookieBuilder cookie)
    {
        cookie.HttpOnly = true;
        cookie.SecurePolicy = CookieSecurePolicy.Always;
        cookie.SameSite = SameSiteMode.Strict;
    }

    private static void UseConsole(WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/error");
            app.UseHsts();
        }
        app.UseHttpsRedirection();
        app.Use((http, next) =>
        {
            http.Response.OnStarting(() =>
            {
                var headers = http.Response.Headers;
                headers.ContentSecurityPolicy = ContentSecurityPolicy;
                headers.XFrameOptions = "DENY";
                headers.XContentTypeOptions = "nosniff";
                headers["Referrer-Policy"] = "no-referrer";
                headers["Cross-Origin-Opener-Policy"] = "same-origin";
                headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
                return Task.CompletedTask;
            });
            return next(http);
        });
        app.UseStaticFiles();
        // the pages show store data: no cache may keep them
        app.Use((http, next) =>
        {
            http.Response.OnStarting(() =>
            {
                http.Response.Headers.CacheControl = "no-store";
                return Task.CompletedTask;
            });
            return next(http);
        });
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapRazorPages();
        app.MapGet("/", () => Results.Redirect("/stores"));
    }
}
