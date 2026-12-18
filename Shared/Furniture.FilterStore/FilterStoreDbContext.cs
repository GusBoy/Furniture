using Microsoft.EntityFrameworkCore;

namespace Furniture.FilterStore;

/// <summary>
/// Owns the migrations of schema <c>filters</c>. No entities: the records are read and written with SQL (FilterStoreSql), so the model
/// stays empty and every migration is SQL, as in schema <c>analytics</c>.
/// </summary>
public sealed class FilterStoreDbContext(DbContextOptions<FilterStoreDbContext> options) : DbContext(options)
{
    public const string Schema = "filters";

    /// <summary>Options for the migration runner: history table <c>filters.__ef_migrations</c>.</summary>
    public static DbContextOptions<FilterStoreDbContext> OptionsFor(string connectionString) =>
        new DbContextOptionsBuilder<FilterStoreDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations", Schema))
            .Options;
}
