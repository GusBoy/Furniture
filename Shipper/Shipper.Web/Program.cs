using NLog.Web;
using Shipper.Application;
using Shipper.Infrastructure;
using Shipper.Web.Hosting;

var builder = WebApplication.CreateBuilder(args);

// One build serves both sites; "Site" (furniture or boats) picks appsettings.{Site}.json.
builder.AddSiteSettings();

builder.Logging.ClearProviders();
builder.Host.UseNLog();

builder.Services
    .AddShipperApplication()
    .AddShipperInfrastructure(builder.Configuration)
    .AddShipperWeb(builder.Configuration);

var app = builder.Build();

app.UseShipperPipeline();

await app.RunAsync().ConfigureAwait(false);

/// <summary>Entry point; public for WebApplicationFactory in the integration tests.</summary>
public partial class Program;
