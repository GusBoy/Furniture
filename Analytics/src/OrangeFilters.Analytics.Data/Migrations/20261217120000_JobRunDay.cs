using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace OrangeFilters.Analytics.Data.Migrations;

/// <summary>
/// The day a nightly run is for (design, decision 18): with two copies of the service, the second one to get the lock sees that
/// the night's run is done and does not run it again. The unique index keeps one successful run per job and day.
/// </summary>
[DbContext(typeof(AnalyticsDbContext))]
[Migration("20261217120000_JobRunDay")]
public sealed class JobRunDay : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);
        migrationBuilder.Sql("""
            SET LOCAL ROLE analytics_owner;
            ALTER TABLE analytics.job_run ADD COLUMN run_for date;
            CREATE UNIQUE INDEX job_run_done ON analytics.job_run (job, run_for) WHERE ok AND run_for IS NOT NULL;
            RESET ROLE;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);
        migrationBuilder.Sql("""
            DROP INDEX IF EXISTS analytics.job_run_done;
            ALTER TABLE analytics.job_run DROP COLUMN IF EXISTS run_for;
            """);
    }
}
