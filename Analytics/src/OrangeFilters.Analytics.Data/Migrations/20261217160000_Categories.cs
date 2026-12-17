using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace OrangeFilters.Analytics.Data.Migrations;

/// <summary>
/// Category names for the screens (design, decision 25): events carry only the category ID, and a screen shows "Living Room" where
/// this table knows it and "Категория #12" where it does not. Nothing fills it yet; the admin is to report names in a later task.
/// The console reads it; analytics_admin removes a store's rows with the store's data.
/// </summary>
[DbContext(typeof(AnalyticsDbContext))]
[Migration("20261217160000_Categories")]
public sealed class Categories : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);
        migrationBuilder.Sql("""
            SET LOCAL ROLE analytics_owner;
            CREATE TABLE analytics.category (
              store_id    int NOT NULL,
              category_id int NOT NULL,
              name        text NOT NULL CHECK (length(name) BETWEEN 1 AND 200),
              updated_at  timestamptz NOT NULL DEFAULT now(),
              PRIMARY KEY (store_id, category_id)
            );
            RESET ROLE;
            GRANT SELECT ON analytics.category TO analytics_read, analytics_admin;
            GRANT DELETE ON analytics.category TO analytics_admin;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);
        migrationBuilder.Sql("DROP TABLE IF EXISTS analytics.category;");
    }
}
