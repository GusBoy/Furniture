using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Npgsql;
using OrangeFilters.Analytics;
using OrangeFilters.Analytics.Admin;
using OrangeFilters.Analytics.Data;
using OrangeFilters.Analytics.Ingest;
using OrangeFilters.Analytics.Jobs;
using OrangeFilters.Analytics.Observability;
using OrangeFilters.Analytics.Partitions;
using OrangeFilters.Analytics.Stores;
using OrangeFilters.Analytics.Writing;

// `migrate`: applies the schema migrations with ConnectionStrings:AnalyticsOwner (a deploy step), then exits.
if (args.Length > 0 && args[0] == "migrate")
{
    var config = new ConfigurationBuilder().AddJsonFile("appsettings.json", optional: true).AddEnvironmentVariables().AddCommandLine(args[1..]).Build();
    await AnalyticsMigrator.MigrateAsync(config.GetConnectionString("AnalyticsOwner")
        ?? throw new InvalidOperationException("ConnectionStrings:AnalyticsOwner is not set")).ConfigureAwait(false);
    return;
}

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 64 * 1024);
builder.Services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(20));
builder.Services.AddOptions<AnalyticsOptions>().BindConfiguration(AnalyticsOptions.Section);

// connection strings come only from configuration (design, decision 17); none is built into the code
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(builder.Configuration.GetConnectionString("Analytics")
    ?? throw new InvalidOperationException("ConnectionStrings:Analytics is not set")));
var jobsConnection = builder.Configuration.GetConnectionString("AnalyticsJobs");
if (!string.IsNullOrEmpty(jobsConnection))
{
    builder.Services.AddSingleton(_ => new JobsDataSource(NpgsqlDataSource.Create(jobsConnection)));
    builder.Services.AddSingleton<PartitionJob>();
    builder.Services.AddHostedService(sp => sp.GetRequiredService<PartitionJob>());
    builder.Services.AddSingleton<NightlyJob>();
    if (builder.Configuration.GetValue($"{AnalyticsOptions.Section}:{nameof(AnalyticsOptions.RunNightly)}", true))
        builder.Services.AddHostedService(sp => sp.GetRequiredService<NightlyJob>());
}
builder.Services.AddSingleton<IngestRates>();
builder.Services.AddAnalyticsTelemetry(builder.Configuration);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(_ => TrackingPlan.Load());
builder.Services.AddSingleton<BatchParser>();
builder.Services.AddSingleton<AnalyticsMetrics>();
builder.Services.AddSingleton(sp => new BidCache(sp.GetRequiredService<TimeProvider>(), TimeSpan.FromHours(1)));
builder.Services.AddSingleton(sp => new EventQueue(sp.GetRequiredService<IOptions<AnalyticsOptions>>().Value.QueueCapacity, sp.GetRequiredService<AnalyticsMetrics>()));
builder.Services.AddSingleton<IEventSink, PostgresEventSink>();
builder.Services.AddSingleton<StoreDirectory>();
builder.Services.AddHostedService<StoreRefresher>();
builder.Services.AddHostedService<EventWriter>();
builder.Services.AddSingleton(sp =>
{
    var perMinute = sp.GetRequiredService<IOptions<AnalyticsOptions>>().Value.RateLimitPerMinute;
    return PartitionedRateLimiter.Create<string, string>(key => RateLimitPartition.GetFixedWindowLimiter(key,
        _ => new FixedWindowRateLimiterOptions { PermitLimit = perMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
builder.Services.AddSingleton<IngestEndpoint>();
builder.Services.AddSingleton<AdminEndpoint>();
var health = builder.Services.AddHealthChecks().AddCheck<PartitionHealthCheck>("partitions", tags: ["ready"]);
if (!string.IsNullOrEmpty(jobsConnection)) health.AddCheck<AlertsHealthCheck>("alerts", tags: ["alerts"]);
else health.AddCheck("alerts", () => HealthCheckResult.Degraded("тревоги не проверяются: не задано подключение задач"), tags: ["alerts"]);

// the client IP (for the rate limit only, never stored) comes from X-Forwarded-For of the known proxies (IIS) alone
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
    foreach (var proxy in builder.Configuration.GetSection($"{AnalyticsOptions.Section}:KnownProxies").Get<string[]>() ?? [])
        o.KnownProxies.Add(IPAddress.Parse(proxy));
});

var app = builder.Build();
app.Services.GetRequiredService<IngestRates>(); // listens from the start, so the first hour is counted
app.UseForwardedHeaders();

app.MapPost("/e", (HttpContext http, IngestEndpoint ingest) => ingest.HandleAsync(http));
if (AdminEndpoint.IsConfigured(app.Services.GetRequiredService<IOptions<AnalyticsOptions>>().Value))
    app.MapPost("/a", (HttpContext http, AdminEndpoint admin) => admin.HandleAsync(http));
app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false, ResponseWriter = WriteHealth });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready"), ResponseWriter = WriteHealth });
app.MapHealthChecks("/health/alerts", new HealthCheckOptions { Predicate = c => c.Tags.Contains("alerts"), ResponseWriter = WriteAlerts });

await app.RunAsync().ConfigureAwait(false);

static Task WriteHealth(HttpContext http, HealthReport report)
{
    http.Response.ContentType = "text/plain; charset=utf-8";
    var reasons = string.Join("; ", report.Entries.Values.Where(e => e.Status != HealthStatus.Healthy).Select(e => e.Description));
    return http.Response.WriteAsync(report.Status == HealthStatus.Healthy ? "готово" : $"не готово: {reasons}");
}

/// <summary>For WebApplicationFactory in the specs.</summary>
static Task WriteAlerts(HttpContext http, HealthReport report)
{
    http.Response.ContentType = "text/plain; charset=utf-8";
    var lines = string.Join("; ", report.Entries.Values.Where(e => e.Status != HealthStatus.Healthy).Select(e => e.Description));
    return http.Response.WriteAsync(report.Status == HealthStatus.Healthy ? "тревог нет" : $"тревоги: {lines}");
}

public partial class Program;
