using Npgsql;
using OrangeFilters.Analytics.Reports;

namespace FilterApp.Web.Analytics;

/// <summary>
/// Where the store owner's Analytics tab reads (task 5.4): the analytics database under its read-only login, or nothing
/// when the app has no connection string for it. The tab gives only the store of its session.
/// </summary>
public interface IOwnerAnalytics
{
    bool IsConnected { get; }

    /// <returns>The screen, or null when it is not an owner screen or the analytics has no such store.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The period is backwards, longer than a year or has one end only.</exception>
    Task<OwnerPage?> PageAsync(StoreHash store, string screen, DateOnly? fromDay, DateOnly? toDay, int? category, CancellationToken ct);
}

/// <summary>No "ConnectionStrings:AnalyticsRead": the tab says analytics is not connected and the app works as before.</summary>
internal sealed class NotConnectedOwnerAnalytics : IOwnerAnalytics
{
    public bool IsConnected => false;

    public Task<OwnerPage?> PageAsync(StoreHash store, string screen, DateOnly? fromDay, DateOnly? toDay, int? category, CancellationToken ct) =>
        Task.FromResult<OwnerPage?>(null);
}

/// <summary>The analytics database through the Reports library, as the console reads it.</summary>
internal sealed class PostgresOwnerAnalytics(NpgsqlDataSource source, TimeProvider time) : IOwnerAnalytics
{
    public bool IsConnected => true;

    public Task<OwnerPage?> PageAsync(StoreHash store, string screen, DateOnly? fromDay, DateOnly? toDay, int? category, CancellationToken ct) =>
        new OwnerReports(new ReportQueries(source)).PageAsync(store.Value, screen, fromDay, toDay, category, time.GetUtcNow(), ct);
}

public static class OwnerAnalyticsRegistration
{
    public const string ConnectionName = "AnalyticsRead";

    /// <summary>The tab's source: PostgreSQL when "ConnectionStrings:AnalyticsRead" is set (the analytics_read login), else none.</summary>
    public static IServiceCollection AddOwnerAnalytics(this IServiceCollection services, IConfiguration configuration)
    {
        if (configuration.GetConnectionString(ConnectionName) is { Length: > 0 } connection)
        {
            services.AddSingleton(_ => NpgsqlDataSource.Create(connection));
            services.AddSingleton<IOwnerAnalytics, PostgresOwnerAnalytics>();
        }
        else
        {
            services.AddSingleton<IOwnerAnalytics, NotConnectedOwnerAnalytics>();
        }

        return services;
    }
}
