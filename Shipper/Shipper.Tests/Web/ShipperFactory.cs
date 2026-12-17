using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shipper.Application.Freight;
using Shipper.Application.Install;
using Shipper.Application.Products;
using Shipper.Application.Rates;
using Shipper.Application.Shipments;
using Shipper.Tests.Fakes;

namespace Shipper.Tests.Web;

/// <summary>
/// The real host of one site (routing, auth cookie, antiforgery, views, JSON, signed payload check, the site's
/// appsettings.{site}.json) with FreightClub, the catalogs, the install store and BigCommerce replaced.
/// </summary>
public sealed class ShipperFactory : WebApplicationFactory<Program>
{
    private readonly string site;

    public ShipperFactory(string site)
    {
        this.site = site;

        // Set here, not in ConfigureWebHost: CreateClient reads them before the server starts.
        ClientOptions.BaseAddress = new Uri("https://localhost");
        ClientOptions.AllowAutoRedirect = false;
    }

    public const string Store = "abc123";

    private readonly string root = Directory.CreateTempSubdirectory("shipper-web-").FullName;

    public FakeFreight Freight { get; } = new();

    public InMemoryBoxCatalog Boxes { get; } = new();

    public InMemoryStoreProducts Products { get; } = new();

    public InMemoryInstallations Installations { get; } = new();

    public RecordingCarrier Carrier { get; } = new();

    public FakeOAuth OAuth { get; } = new();

    public FakeStoreCatalog StoreCatalog { get; } = new();

    public void Installed() =>
        Installations.Saved[Store] = new Installation(StoreHash.Parse(Store), "42", "owner@example.com", "token-1");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Site", site);
        builder.UseSetting("BigCommerce:ClientId", Payloads.ClientId);
        builder.UseSetting("BigCommerce:ClientSecret", Payloads.Secret);
        builder.UseSetting("BigCommerce:RedirectUri", "https://localhost/provider/auth");
        builder.UseSetting("FreightClub:BaseUrl", "https://freight.example.test");
        builder.UseSetting("FreightClub:ApiKey", "test-key");
        builder.UseSetting("ConnectionStrings:Shipper", "Server=unused-in-tests");
        builder.UseSetting("Storage:DataPath", Path.Combine(root, "data"));
        builder.UseSetting("DataProtection:KeysPath", Path.Combine(root, "keys"));

        // The values that come from the legacy Web.config at deploy (appsettings.{site}.json leaves them empty).
        var furniture = site == "furniture";
        builder.UseSetting("Shipper:CarrierCode", furniture ? Sites.FurnitureCarrier : Sites.BoatsCarrier);
        builder.UseSetting("Shipper:DispatchDays", furniture ? "3" : "2");
        builder.UseSetting("Shipper:Freight:ServiceLevel", furniture ? "Threshold" : "CurbsideLiftGate");
        builder.UseSetting("Shipper:Quotes:ServiceLevels:0", furniture ? "WhiteGlove" : "CurbsideLiftGate");
        builder.UseSetting("Shipper:Quotes:ServiceLevels:1", furniture ? "Threshold" : "Curbside");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IFreightRateService>();
            services.AddSingleton<IFreightRateService>(Freight);
            services.RemoveAll<IBoxCatalog>();
            services.AddSingleton<IBoxCatalog>(Boxes);
            services.RemoveAll<IStoreProductCatalog>();
            services.AddSingleton<IStoreProductCatalog>(Products);
            services.RemoveAll<IInstallationStore>();
            services.AddSingleton<IInstallationStore>(Installations);
            services.RemoveAll<ICarrierConnector>();
            services.AddSingleton<ICarrierConnector>(Carrier);
            services.RemoveAll<IBigCommerceOAuthClient>();
            services.AddSingleton<IBigCommerceOAuthClient>(OAuth);
            services.RemoveAll<IBigCommerceCatalog>();
            services.AddSingleton<IBigCommerceCatalog>(StoreCatalog);
            services.RemoveAll<ILocalDeliveryZones>();
            services.AddSingleton<ILocalDeliveryZones>(new Zones("20001"));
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
