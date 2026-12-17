using Microsoft.EntityFrameworkCore;

namespace OrangeFilters.Analytics.Data;

/// <summary>
/// Owns the migrations of schema <c>analytics</c>. There are no entities: events are written with binary COPY and read with SQL
/// (design, decision 5), so the model stays empty and every migration is SQL.
/// </summary>
public sealed class AnalyticsDbContext(DbContextOptions<AnalyticsDbContext> options) : DbContext(options)
{
    public const string Schema = "analytics";

    /// <summary>Options for the migration runner: history table in schema <c>analytics</c>.</summary>
    public static DbContextOptions<AnalyticsDbContext> OptionsFor(string connectionString) =>
        new DbContextOptionsBuilder<AnalyticsDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations", Schema))
            .Options;
}
