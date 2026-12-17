using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace OrangeFilters.Analytics.Data.Migrations;

/// <summary>
/// Roles, schema <c>analytics</c>, the partitioned event table and its rollups (design, decision 5). Roles are group roles without
/// login: the server's logins are made members of them (analytics_app for the ingest, analytics_jobs for the jobs, analytics_read and
/// analytics_admin for the console). Partitions are made by the partition job, not by migrations.
/// </summary>
[DbContext(typeof(AnalyticsDbContext))]
[Migration("20261217000000_Initial")]
public sealed class Initial : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);
        migrationBuilder.Sql(Sql.Roles);
        migrationBuilder.Sql(Sql.Tables);
        migrationBuilder.Sql(Sql.Grants);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);
        migrationBuilder.Sql("DROP SCHEMA IF EXISTS analytics CASCADE;");
    }

    private static class Sql
    {
        public const string Roles = """
            DO $$
            BEGIN
              IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'analytics_owner') THEN CREATE ROLE analytics_owner NOLOGIN; END IF;
              IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'analytics_app')   THEN CREATE ROLE analytics_app NOLOGIN; END IF;
              IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'analytics_jobs')  THEN CREATE ROLE analytics_jobs NOLOGIN; END IF;
              IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'analytics_read')  THEN CREATE ROLE analytics_read NOLOGIN; END IF;
              IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'analytics_admin') THEN CREATE ROLE analytics_admin NOLOGIN; END IF;
            END $$;
            GRANT analytics_owner TO analytics_jobs;  -- partitions are created and dropped by the owner of the parent table
            """;

        public const string Tables = """
            CREATE SCHEMA IF NOT EXISTS analytics AUTHORIZATION analytics_owner;
            ALTER SCHEMA analytics OWNER TO analytics_owner;  -- EF Core may have made it already, for its history table
            SET LOCAL ROLE analytics_owner;

            CREATE TABLE analytics.store (
              store_id        int PRIMARY KEY,
              domain          text NOT NULL,
              store_hash      text,
              ingest_key      text NOT NULL UNIQUE,
              mode            text NOT NULL DEFAULT 'off' CHECK (mode IN ('off','counts','full')),
              sample_rate     real NOT NULL DEFAULT 1 CHECK (sample_rate >= 0 AND sample_rate <= 1),
              time_zone       text NOT NULL DEFAULT 'UTC',
              created_at      timestamptz NOT NULL DEFAULT now(),
              uninstalled_at  timestamptz
            );

            CREATE TABLE analytics.event (
              id             bigint GENERATED ALWAYS AS IDENTITY,
              store_id       int NOT NULL,
              received_at    timestamptz NOT NULL,
              client_at      timestamptz,
              visitor_id     uuid,
              session_id     uuid,
              page_view_id   uuid NOT NULL,
              seq            int NOT NULL,
              name           text NOT NULL,
              page_type      smallint NOT NULL,
              category_id    int,
              facet          text,
              value          text,
              after_count    int,
              product_id     int,
              position       int,
              device         smallint NOT NULL,
              client_version text NOT NULL,
              props          jsonb NOT NULL DEFAULT '{}'
            ) PARTITION BY RANGE (received_at);

            CREATE TABLE analytics.event_default PARTITION OF analytics.event DEFAULT;

            CREATE INDEX event_received_brin ON analytics.event USING brin (received_at);
            CREATE INDEX event_store_time ON analytics.event (store_id, received_at);
            CREATE INDEX event_store_visitor ON analytics.event (store_id, visitor_id, received_at) WHERE visitor_id IS NOT NULL;
            CREATE INDEX event_store_session ON analytics.event (store_id, session_id, seq) WHERE session_id IS NOT NULL;
            CREATE INDEX event_page_view_seq ON analytics.event (store_id, page_view_id, seq);

            CREATE TABLE analytics.daily_store (
              store_id int NOT NULL, day date NOT NULL,
              list_views int NOT NULL DEFAULT 0, sessions_with_filter int NOT NULL DEFAULT 0, zero_result_views int NOT NULL DEFAULT 0,
              leaves_without_click int NOT NULL DEFAULT 0, product_clicks int NOT NULL DEFAULT 0, searches int NOT NULL DEFAULT 0,
              zero_result_searches int NOT NULL DEFAULT 0, events int NOT NULL DEFAULT 0,
              PRIMARY KEY (store_id, day)
            );
            CREATE TABLE analytics.daily_facet (
              store_id int NOT NULL, day date NOT NULL, category_id int NOT NULL DEFAULT 0, facet text NOT NULL, value text NOT NULL,
              applies int NOT NULL DEFAULT 0, removes int NOT NULL DEFAULT 0, quick_removes int NOT NULL DEFAULT 0,
              zero_results int NOT NULL DEFAULT 0, clicks_after int NOT NULL DEFAULT 0, sessions int NOT NULL DEFAULT 0,
              PRIMARY KEY (store_id, day, category_id, facet, value)
            );
            CREATE TABLE analytics.daily_search (
              store_id int NOT NULL, day date NOT NULL, term text NOT NULL,
              searches int NOT NULL DEFAULT 0, zero_results int NOT NULL DEFAULT 0, corrected int NOT NULL DEFAULT 0,
              PRIMARY KEY (store_id, day, term)
            );
            CREATE TABLE analytics.daily_zero (
              store_id int NOT NULL, day date NOT NULL, category_id int NOT NULL DEFAULT 0, sel text NOT NULL,
              views int NOT NULL DEFAULT 0,
              PRIMARY KEY (store_id, day, category_id, sel)
            );

            CREATE TABLE analytics.admin_event (
              id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
              store_id int NOT NULL, user_hash text, at timestamptz NOT NULL, name text NOT NULL, props jsonb NOT NULL DEFAULT '{}'
            );
            CREATE INDEX admin_event_store_time ON analytics.admin_event (store_id, at);
            CREATE TABLE analytics.settings_history (
              id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
              store_id int NOT NULL, user_hash text, at timestamptz NOT NULL, before jsonb, after jsonb NOT NULL, changed text[] NOT NULL
            );
            CREATE INDEX settings_history_store_time ON analytics.settings_history (store_id, at);
            CREATE TABLE analytics.audit_log (
              id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
              at timestamptz NOT NULL DEFAULT now(), actor text NOT NULL, action text NOT NULL, store_id int, details jsonb NOT NULL DEFAULT '{}'
            );
            CREATE TABLE analytics.job_run (
              id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
              job text NOT NULL, started_at timestamptz NOT NULL, finished_at timestamptz, ok boolean, details text
            );
            RESET ROLE;
            """;

        public const string Grants = """
            GRANT USAGE ON SCHEMA analytics TO analytics_app, analytics_jobs, analytics_read, analytics_admin;
            -- the ingest: reads the stores, inserts events and admin events, nothing else
            GRANT SELECT ON analytics.store TO analytics_app;
            GRANT INSERT ON analytics.event, analytics.admin_event, analytics.settings_history TO analytics_app;
            -- the console
            GRANT SELECT ON ALL TABLES IN SCHEMA analytics TO analytics_read, analytics_admin;
            GRANT INSERT, UPDATE ON analytics.store TO analytics_admin;
            GRANT DELETE ON analytics.event, analytics.daily_store, analytics.daily_facet, analytics.daily_search, analytics.daily_zero,
              analytics.admin_event, analytics.settings_history TO analytics_admin;
            GRANT INSERT ON analytics.audit_log TO analytics_admin;
            """;
    }
}
