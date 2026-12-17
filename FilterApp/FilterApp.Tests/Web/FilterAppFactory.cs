using FilterApp.Application.Abstractions;
using FilterApp.Application.Stores;
using FilterApp.Tests.Fakes;
using FurnitureCommon.Filters;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FilterApp.Tests.Web;

/// <summary>
/// The real app (routing, auth cookie, antiforgery, views, signed payload check, settings files in a temp folder) with
/// the database, BigCommerce and SMTP replaced by in-memory doubles.
/// </summary>
public sealed class FilterAppFactory : WebApplicationFactory<Program>
{
    public const string Store = "abc123";

    private readonly string root = Directory.CreateTempSubdirectory("filterapp-web-").FullName;

    public InMemoryStoreRepository Stores { get; } = new();

    public RecordingStorefrontSetup Storefront { get; } = new();

    public FakeOAuthClient OAuth { get; } = new();

    public FakeNotifier Notifier { get; } = new();

    public RecordingAdminEvents Admin { get; } = new();

    public FakeOwnerAnalytics Analytics { get; } = new();

    public string SettingsPath => Path.Combine(root, "settings", Store, "settings.json");

    public FilterAppFactory()
    {
        ClientOptions.BaseAddress = new Uri("https://localhost");
        ClientOptions.AllowAutoRedirect = false;
    }

    public void Installed() => Stores.Add(new StoreRecord(StoreHash.Parse(Store), Payloads.ClientId, "token-1", "42", "owner@example.com"));

    public void WithSettings(Action<FilterSettings>? change = null)
    {
        var settings = FilterSettings.ForNewStore(Store);
        settings.FiltersViewModels =
        [
            new CheckBoxViewModel { Id = 1, Text = "Color", IsChecked = true },
            new CheckBoxViewModel { Id = 2, Text = "Size", IsChecked = false },
        ];
        change?.Invoke(settings);
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, Newtonsoft.Json.JsonConvert.SerializeObject(settings));
    }

    public FilterSettings? ReadSettings() =>
        File.Exists(SettingsPath) ? Newtonsoft.Json.JsonConvert.DeserializeObject<FilterSettings>(File.ReadAllText(SettingsPath)) : null;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        Directory.CreateDirectory(Path.Combine(root, "settings"));
        builder.UseSetting("BigCommerce:ClientId", Payloads.ClientId);
        builder.UseSetting("BigCommerce:ClientSecret", Payloads.Secret);
        builder.UseSetting("BigCommerce:RedirectUri", "https://localhost/home/auth");
        builder.UseSetting("Storage:SettingsRoot", Path.Combine(root, "settings"));
        builder.UseSetting("DataProtection:KeysPath", Path.Combine(root, "keys"));
        builder.UseSetting("ConnectionStrings:FilterApp", "Server=unused-in-tests");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IStoreRepository>();
            services.AddSingleton<IStoreRepository>(Stores);
            services.RemoveAll<IStorefrontSetup>();
            services.AddSingleton<IStorefrontSetup>(Storefront);
            services.RemoveAll<IBigCommerceOAuthClient>();
            services.AddSingleton<IBigCommerceOAuthClient>(OAuth);
            services.RemoveAll<IAppInstalledNotifier>();
            services.AddSingleton<IAppInstalledNotifier>(Notifier);
            services.RemoveAll<IAdminEvents>();
            services.AddSingleton<IAdminEvents>(Admin);
            services.RemoveAll<FilterApp.Web.Analytics.IOwnerAnalytics>();
            services.AddSingleton<FilterApp.Web.Analytics.IOwnerAnalytics>(Analytics);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
