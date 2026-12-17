using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace OrangeFilters.ConsoleApp.Accounts;

/// <summary>
/// The console's users (design, decision 26): Identity's own model, schema version 3 (with passkeys), in tables analytics.console_*.
/// The tables are made by the SQL migration ConsoleUsers of OrangeFilters.Analytics.Data, which holds what EF Core generates for this
/// model, so the console has no EF migrations of its own and its login cannot change the schema.
/// </summary>
internal sealed class ConsoleIdentityDb(DbContextOptions<ConsoleIdentityDb> options) : IdentityDbContext<IdentityUser>(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("analytics");
        base.OnModelCreating(builder);
        foreach (var entity in builder.Model.GetEntityTypes())
        {
            if (entity.GetTableName() is { } table && !entity.IsOwned())
                entity.SetTableName("console_" + table.Replace("AspNet", "", StringComparison.Ordinal).ToLowerInvariant());
        }
    }
}
