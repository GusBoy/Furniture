using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using OrangeFilters.Analytics.Writing;

namespace OrangeFilters.Analytics.Observability;

/// <summary>
/// OpenTelemetry (design, decision 15): the service's meter, ASP.NET Core and Npgsql. Exported over OTLP only when the standard
/// setting OTEL_EXPORTER_OTLP_ENDPOINT is given (environment or configuration), so no address is built into the code.
/// </summary>
public static class TelemetrySetup
{
    public const string ServiceName = "orangefilters-analytics";

    public static bool ExportsOtlp(IConfiguration configuration) =>
        !string.IsNullOrWhiteSpace(configuration?["OTEL_EXPORTER_OTLP_ENDPOINT"]);

    public static IServiceCollection AddAnalyticsTelemetry(this IServiceCollection services, IConfiguration configuration,
        Action<MeterProviderBuilder>? moreMetrics = null)
    {
        var otlp = ExportsOtlp(configuration);
        services.AddOpenTelemetry()
            .ConfigureResource(r => r.AddService(ServiceName))
            .WithMetrics(m =>
            {
                m.AddMeter(AnalyticsMetrics.MeterName).AddAspNetCoreInstrumentation();
                moreMetrics?.Invoke(m);
                if (otlp) m.AddOtlpExporter();
            })
            .WithTracing(t =>
            {
                t.AddAspNetCoreInstrumentation(o => o.Filter = c => !c.Request.Path.StartsWithSegments("/health")).AddNpgsql();
                if (otlp) t.AddOtlpExporter();
            });
        return services;
    }
}
