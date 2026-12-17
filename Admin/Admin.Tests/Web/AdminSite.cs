using System.Net;
using System.Text.RegularExpressions;
using Admin.Tests.Fakes;
using Furniture.LegacyConfig;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace Admin.Tests.Web;

/// <summary>
/// One admin site in memory, over https://localhost as in production (RequireHttps on), reading a prepared copy of a
/// made-up old Web.config. The database is not reachable, so the readiness check fails.
/// </summary>
public sealed class AdminSite<TProgram> : WebApplicationFactory<TProgram>
    where TProgram : class
{
    private readonly string folder = Directory.CreateTempSubdirectory("admin-site-").FullName;

    public AdminSite()
    {
        ConfigPath = Path.Combine(folder, "legacy.config");
        File.WriteAllText(ConfigPath, LegacyConfigDocument.Prepare(Configs.Document()).ToString());
        ClientOptions.BaseAddress = new Uri("https://localhost");
        ClientOptions.AllowAutoRedirect = false;
    }

    public string ConfigPath { get; }

    /// <summary>Starts at the real time: the sign-in cookie is persistent (as the old SetAuthCookie(name, true)), and the
    /// test client's cookie container drops a cookie whose Expires is already past by the real clock.</summary>
    public FakeTimeProvider Time { get; } = new(TimeProvider.System.GetUtcNow());

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Admin:LegacyConfigPath", ConfigPath);
        builder.UseSetting("Admin:LegacyContentRoot", folder);
        builder.UseSetting("Admin:RequireLegacyConfig", "false");
        builder.UseSetting("Admin:RequireHttps", "true");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Time);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>A client that is signed in as the made-up admin.</summary>
    public async Task<HttpClient> SignedInClientAsync()
    {
        var client = CreateClient();
        var response = await Browser.SignInAsync(client, Configs.AdminUser, Configs.AdminPassword);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return client;
    }
}

/// <summary>What a browser does on the sign-in form.</summary>
public static partial class Browser
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>The antiforgery token of the form on <paramref name="path"/>.</summary>
    public static async Task<string> TokenAsync(HttpClient client, string path = "/Account/Login")
    {
        var page = await client.GetStringAsync(path, Ct);
        var match = TokenField().Match(page);
        Assert.True(match.Success, "The page has no antiforgery token.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    /// <summary>Posts the sign-in form as a browser would.</summary>
    public static async Task<HttpResponseMessage> SignInAsync(HttpClient client, string user, string password, string? returnUrl = null)
    {
        var token = await TokenAsync(client);
        var path = returnUrl is null ? "/Account/Login" : "/Account/Login?ReturnUrl=" + Uri.EscapeDataString(returnUrl);
        return await client.PostAsync(path, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Login"] = user,
            ["Pwd"] = password,
            ["__RequestVerificationToken"] = token,
        }), Ct);
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex TokenField();
}
