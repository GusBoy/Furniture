using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace OrangeFilters.Analytics.Data.Migrations;

/// <summary>
/// Gus's notes and tags on a client (CRM, task 5.6). The console writes them as analytics_admin, each with its line in
/// analytics.audit_log; the screens read them as analytics_read. They go with the store's data when it is deleted. Tags are free
/// text for now (Q-CRM-2 open), the card suggests "VIP", "нужна помощь" and "будущий заказчик услуг".
/// </summary>
[DbContext(typeof(AnalyticsDbContext))]
[Migration("20261217200000_ClientNotes")]
public sealed class ClientNotes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);
        migrationBuilder.Sql("""
            SET LOCAL ROLE analytics_owner;
            CREATE TABLE analytics.client_note (
              id       bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
              store_id int NOT NULL,
              at       timestamptz NOT NULL,
              author   text NOT NULL,
              text     text NOT NULL CHECK (length(text) BETWEEN 1 AND 2000)
            );
            CREATE INDEX client_note_store ON analytics.client_note (store_id, at DESC);
            CREATE TABLE analytics.client_tag (
              store_id int NOT NULL,
              tag      text NOT NULL CHECK (length(tag) BETWEEN 1 AND 40),
              at       timestamptz NOT NULL,
              author   text NOT NULL,
              PRIMARY KEY (store_id, tag)
            );
            RESET ROLE;
            GRANT SELECT ON analytics.client_note, analytics.client_tag TO analytics_read, analytics_admin;
            GRANT INSERT, DELETE ON analytics.client_note, analytics.client_tag TO analytics_admin;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);
        migrationBuilder.Sql("DROP TABLE IF EXISTS analytics.client_note; DROP TABLE IF EXISTS analytics.client_tag;");
    }
}
