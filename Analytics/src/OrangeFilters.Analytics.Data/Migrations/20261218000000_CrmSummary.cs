using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace OrangeFilters.Analytics.Data.Migrations;

/// <summary>
/// The CRM summary over all stores (task 5.7, design decision 33):
/// <list type="bullet">
/// <item>analytics.category gets <c>products</c>: how many visible products the category has, as the feed generator last counted
/// them. Null for a category that is no longer in the catalog (its name stays for older reports) or that was never counted.</item>
/// <item>analytics.catalog: the store's catalog size from the same report.</item>
/// <item>analytics.client_profile: what only Gus knows of a client (plan, what they pay, why they left), typed in the console until
/// billing data and an uninstall survey exist.</item>
/// </list>
/// The admin ingest (analytics_app) writes the catalog; the console (analytics_admin) writes the profile.
/// </summary>
[DbContext(typeof(AnalyticsDbContext))]
[Migration("20261218000000_CrmSummary")]
public sealed class CrmSummary : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);
        migrationBuilder.Sql("""
            SET LOCAL ROLE analytics_owner;
            ALTER TABLE analytics.category ADD COLUMN products int CHECK (products >= 0);
            CREATE TABLE analytics.catalog (
              store_id    int PRIMARY KEY,
              products    int NOT NULL CHECK (products >= 0),
              categories  int NOT NULL CHECK (categories >= 0),
              reported_at timestamptz NOT NULL
            );
            CREATE TABLE analytics.client_profile (
              store_id         int PRIMARY KEY,
              plan             text CHECK (length(plan) BETWEEN 1 AND 60),
              monthly_price    numeric(10,2) CHECK (monthly_price >= 0),
              uninstall_reason text CHECK (length(uninstall_reason) BETWEEN 1 AND 500),
              updated_by       text NOT NULL,
              updated_at       timestamptz NOT NULL
            );
            RESET ROLE;
            GRANT SELECT ON analytics.catalog, analytics.client_profile TO analytics_read, analytics_admin;
            GRANT SELECT (store_id, category_id, name, products, updated_at), INSERT (store_id, category_id, name, products, updated_at),
                  UPDATE (name, products, updated_at) ON analytics.category TO analytics_app;
            GRANT SELECT, INSERT, UPDATE (products, categories, reported_at) ON analytics.catalog TO analytics_app;
            GRANT INSERT, UPDATE (plan, monthly_price, uninstall_reason, updated_by, updated_at) ON analytics.client_profile TO analytics_admin;
            GRANT DELETE ON analytics.catalog, analytics.client_profile, analytics.mode_request TO analytics_admin;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);
        migrationBuilder.Sql("""
            DROP TABLE IF EXISTS analytics.client_profile;
            DROP TABLE IF EXISTS analytics.catalog;
            ALTER TABLE analytics.category DROP COLUMN IF EXISTS products;
            """);
    }
}
