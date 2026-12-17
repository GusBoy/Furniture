using FilterApp.Application;
using FilterApp.Infrastructure;
using FilterApp.Web.Hosting;
using NLog.Web;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Host.UseNLog();

builder.Services
    .AddFilterAppApplication()
    .AddFilterAppInfrastructure(builder.Configuration)
    .AddFilterAppWeb(builder.Configuration);

var app = builder.Build();

app.UseFilterAppPipeline();

await app.RunAsync().ConfigureAwait(false);

/// <summary>Entry point; public for WebApplicationFactory in the integration tests.</summary>
public partial class Program;
