using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace OrangeFilters.Analytics.Data.Migrations;

/// <summary>
/// The console asks for a store's analytics mode (task 5.3.1, arch.md "Консоль → смена режима"). The console holds no BigCommerce
/// tokens, so it only writes the request (analytics_admin); FilterApp.Web, which knows the store's settings file and tags, applies
/// it as a member of the new role analytics_modes and marks it. At most one request per store waits (the partial unique index): a
/// new one replaces it. The screens read the requests as analytics_read.
/// </summary>
[DbContext(typeof(AnalyticsDbContext))]
[Migration("20261217220000_ModeRequests")]
public sealed class ModeRequests : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);
        migrationBuilder.Sql("""
            DO $$ BEGIN
              IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'analytics_modes') THEN CREATE ROLE analytics_modes NOLOGIN; END IF;
            END $$;
            SET LOCAL ROLE analytics_owner;
            CREATE TABLE analytics.mode_request (
              id           bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
              store_id     int NOT NULL,
              mode         text NOT NULL CHECK (mode IN ('off', 'counts', 'full')),
              sample_rate  real CHECK (sample_rate > 0 AND sample_rate <= 1),
              requested_by text NOT NULL,
              requested_at timestamptz NOT NULL,
              applied_at   timestamptz,
              result       text CHECK (result IN ('applied', 'not_installed', 'not_ready', 'failed')),
              CHECK ((applied_at IS NULL) = (result IS NULL))
            );
            CREATE UNIQUE INDEX mode_request_one_waiting ON analytics.mode_request (store_id) WHERE applied_at IS NULL;
            CREATE INDEX mode_request_store ON analytics.mode_request (store_id, requested_at DESC);
            RESET ROLE;
            GRANT USAGE ON SCHEMA analytics TO analytics_modes;
            GRANT SELECT ON analytics.mode_request TO analytics_read, analytics_admin, analytics_modes;
            GRANT INSERT, UPDATE (mode, sample_rate, requested_by, requested_at), DELETE ON analytics.mode_request TO analytics_admin;
            GRANT UPDATE (applied_at, result) ON analytics.mode_request TO analytics_modes;
            GRANT SELECT (store_id, store_hash) ON analytics.store TO analytics_modes;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);
        migrationBuilder.Sql("DROP TABLE IF EXISTS analytics.mode_request;");
    }
}
