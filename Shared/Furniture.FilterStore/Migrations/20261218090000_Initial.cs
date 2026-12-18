using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Furniture.FilterStore.Migrations;

/// <summary>
/// Roles, schema <c>filters</c> and the store table (AD-F6). The table is FilterAppSettingsBigCommerce of SQL Server with snake_case
/// names and one change: <c>store_id</c> is unique, so a store has one record (SQL Server allowed duplicates and picked the last
/// synchronised one; the transfer tool copies that row only). Roles are group roles without login; the server's logins are made
/// members of them:
/// <list type="bullet">
/// <item><c>filters_worker</c>: the filter service. Reads the records, writes only the run columns (status, report, last sync).</item>
/// <item><c>filters_app</c>: the BigCommerce app. Reads, inserts on install, refreshes token and installer, deletes on uninstall.</item>
/// <item><c>filters_contacts</c>: for other schemas (the analytics console): store, name, domain and installer e-mail, read only.</item>
/// </list>
/// </summary>
[DbContext(typeof(FilterStoreDbContext))]
[Migration("20261218090000_Initial")]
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
        migrationBuilder.Sql("DROP TABLE IF EXISTS filters.store;");
    }

    private static class Sql
    {
        public const string Roles = """
            DO $$
            BEGIN
              IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'filters_owner')    THEN CREATE ROLE filters_owner NOLOGIN; END IF;
              IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'filters_worker')   THEN CREATE ROLE filters_worker NOLOGIN; END IF;
              IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'filters_app')      THEN CREATE ROLE filters_app NOLOGIN; END IF;
              IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'filters_contacts') THEN CREATE ROLE filters_contacts NOLOGIN; END IF;
            END $$;
            """;

        public const string Tables = """
            CREATE SCHEMA IF NOT EXISTS filters AUTHORIZATION filters_owner;
            ALTER SCHEMA filters OWNER TO filters_owner;  -- EF Core may have made it already, for its history table
            SET LOCAL ROLE filters_owner;

            CREATE TABLE filters.store (
              settings_id                      uuid PRIMARY KEY,
              store_id                         text UNIQUE,
              name                             text,
              domain                           text,
              client_id                        text,
              access_token                     text,
              web_dav_user                     text,
              web_dav_token                    text,
              web_dav_path                     text,
              dont_load_products_from_sub_cats boolean NOT NULL DEFAULT false,
              dont_add_cats_to_filter          boolean NOT NULL DEFAULT false,
              logins                           text,
              filter_list                      text,
              user_id                          text,
              user_email                       text,
              current_status                   text,
              -- Server time without zone, as in SQL Server (DateTime.Now of the generator): the transferred values stay comparable.
              last_sync                        timestamp,
              skip_categories                  text,
              legacy_files                     boolean NOT NULL DEFAULT true,
              last_run_report                  text
            );

            COMMENT ON TABLE filters.store IS 'One record per BigCommerce store of the filter app (was FilterAppSettingsBigCommerce).';
            COMMENT ON COLUMN filters.store.skip_categories IS 'Administrator only: page addresses (;-separated) the generator skips.';
            COMMENT ON COLUMN filters.store.legacy_files IS 'Administrator only: also write the files of the old storefront client.';
            COMMENT ON COLUMN filters.store.last_sync IS 'Last fully successful generator run; NULL until the first one.';
            RESET ROLE;  -- EF Core writes its history row as the migrating login
            """;

        public const string Grants = """
            GRANT USAGE ON SCHEMA filters TO filters_worker, filters_app, filters_contacts;

            GRANT SELECT ON filters.store TO filters_worker;
            GRANT UPDATE (current_status, last_run_report, last_sync) ON filters.store TO filters_worker;

            GRANT SELECT, INSERT, DELETE ON filters.store TO filters_app;
            GRANT UPDATE (client_id, access_token, user_id, user_email, name, domain, web_dav_path, web_dav_token, web_dav_user)
              ON filters.store TO filters_app;

            GRANT SELECT (store_id, name, domain, user_email) ON filters.store TO filters_contacts;
            """;
    }
}
