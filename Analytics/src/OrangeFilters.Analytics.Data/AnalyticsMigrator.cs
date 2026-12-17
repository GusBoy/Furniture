using Microsoft.EntityFrameworkCore;

namespace OrangeFilters.Analytics.Data;

/// <summary>
/// Applies the schema migrations. Run by an owner-level login (a deploy step or the tests), never by the ingest service, whose
/// role may only insert events (design, decision 5).
/// </summary>
public static class AnalyticsMigrator
{
    public static async Task MigrateAsync(string ownerConnectionString, CancellationToken cancellationToken = default)
    {
        await using var db = new AnalyticsDbContext(AnalyticsDbContext.OptionsFor(ownerConnectionString));
        await db.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
    }
}
