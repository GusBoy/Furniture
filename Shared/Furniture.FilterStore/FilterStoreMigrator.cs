using Microsoft.EntityFrameworkCore;

namespace Furniture.FilterStore;

/// <summary>
/// Applies the migrations of schema <c>filters</c>. Run by an owner-level login (the service's <c>migrate</c> command in a deploy step,
/// or the tests), never by the running services: their roles may only read and write records.
/// </summary>
public static class FilterStoreMigrator
{
    public static async Task MigrateAsync(string ownerConnectionString, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerConnectionString);
        await using var db = new FilterStoreDbContext(FilterStoreDbContext.OptionsFor(ownerConnectionString));
        await db.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Migrations not applied yet, oldest first (for a dry run of the deploy step).</summary>
    public static async Task<IReadOnlyList<string>> PendingAsync(string ownerConnectionString, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerConnectionString);
        await using var db = new FilterStoreDbContext(FilterStoreDbContext.OptionsFor(ownerConnectionString));
        return [.. await db.Database.GetPendingMigrationsAsync(cancellationToken).ConfigureAwait(false)];
    }
}
