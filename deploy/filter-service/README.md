# Filter service on a Linux server (Docker)

The .NET 10 filter-only service (`Worker/FurnitureWorker.FilterHost`): the `StartFilter` job (builds every store's
filter files and uploads them to the store's WebDAV) and the Work API filter routes `RunFilter`, `StatusFilter`,
`GetFilterDomains`, used by FilterApp and the banner.orange5.com panel. Plan: `_bmad-output/migration-plan-dotnet10/scope-filters-only.md`, phase F1.

## Build

```bash
docker build -f deploy/filter-service/Dockerfile -t orange5/filter-service .      # from the repository root
```

`Dockerfile.dockerignore` is an allow-list: only the filter projects are sent to the build, and no `*.config` or `*.txt`
file of the repository, so no setting or key ends up in the image. Behind a TLS-inspecting proxy add
`--network host --build-arg HTTPS_PROXY=... --secret id=ca,src=<proxy CA file>`.

## Database: PostgreSQL, shared with analytics

The service keeps no data in SQL Server any more. Its only table, the store records (old `FilterAppSettingsBigCommerce`),
is `filters.store` in the same PostgreSQL instance as filter analytics: schema `filters` beside schema `analytics`, each
with its own migrations history (`filters.__ef_migrations`, `analytics.__ef_migrations`) and its own roles, so either can
be migrated or rolled back without the other.

| Role (NOLOGIN group) | Who logs in with it | Rights |
|---|---|---|
| `filters_owner` | nobody at run time; `migrate` switches to it | owns the schema and the table |
| `filters_worker` | `of_filter_worker`, this service | read stores; update only `current_status`, `last_run_report`, `last_sync` |
| `filters_app` | `of_filter_app`, FilterApp | insert, delete, update token/installer/name/domain/WebDAV columns |
| `filters_contacts` | granted to `analytics_admin` | read `store_id`, `name`, `domain`, `user_email`; never tokens |

```bash
cp deploy/filter-service/.env.example deploy/filter-service/.env          # passwords; .env is git-ignored
docker compose -f deploy/filter-service/docker-compose.yml up -d postgres
docker compose -f deploy/filter-service/docker-compose.yml run --rm migrate     # also: migrate --dry-run lists pending
psql "host=127.0.0.1 dbname=orange5 user=postgres" -v worker_password=... -v app_password=... \
  -f deploy/filter-service/postgres/create-logins.sql                          # once; idempotent
```

The running service gets only `ConnectionStrings__Filters` (the worker login); `migrate` alone gets
`ConnectionStrings__FiltersOwner`. If the analytics schema is migrated into the same database later, run
`create-logins.sql` again: it grants `filters_contacts` to `analytics_admin` once that role exists. Data from the old SQL
Server table is loaded once at the cutover from a CSV export of the whole table (owner's decision, 2026-12-18):

```bash
PSQL="docker compose -f deploy/filter-service/docker-compose.yml exec -T postgres psql -U postgres -d orange5" \
  deploy/filter-service/postgres/load-stores.sh export.csv      # one transaction; REPLACE=1 loads over existing rows
```

It matches columns by header name, keeps one record per store (the one the old code picked) and prints only counts. The
export holds store tokens and WebDAV passwords: keep it off git and delete it after the load. `tools/filter-store-transfer`
does the same straight from SQL Server, if a direct connection is ever easier.

If FilterApp or the analytics console run on another host, set `PG_BIND` to the private address, allow only those hosts in
`pg_hba.conf`, and turn on TLS (`ssl=on` and `SSL Mode=Require` in their connection strings).

## Settings

The legacy filter code still reads its settings with `ConfigurationManager`, so the service needs the prepared copy of the
old `FurnitureService.exe.config`, as before (keys stay where they are until phase F4):

```bash
dotnet Worker/FurnitureWorker.FilterHost/bin/Release/net10.0/FurnitureWorker.FilterHost.dll --prepare-config <FurnitureService.exe.config>
mkdir -p deploy/filter-service/config && cp <that output> deploy/filter-service/config/FurnitureWorker.FilterHost.dll.config
```

The file is mounted read-only at `/app/FurnitureWorker.FilterHost.dll.config`. Keys the service uses: `ExportBigCommercePause`,
`BigcommerceSettingsTopFolderName`, `Orange5FilterAPI` (StartFilter's time; empty = never), `SecretKeyToRunFurnitureService`
(the Work API key). `AshleySql` is no longer needed (the stores come from PostgreSQL). `ServiceApiUrl` is overridden: the container always listens on 8080. Any `Worker__*` environment
variable overrides the file.

## Run beside the old Windows service

```bash
FILTER_PORT=8080 docker compose -f deploy/filter-service/docker-compose.yml up -d --build filter-service
curl -fs http://localhost:8080/health/ready          # "ready" includes a check that filters.store is reachable
```

0. Load the store records once: `load-stores.sh` with a fresh CSV export of the table. From then on the old service
   and FilterApp must not write store records to SQL Server: switch FilterApp to PostgreSQL (`ConnectionStrings:Filters`)
   in the same window.
1. Start it with `Orange5FilterAPI` empty and check one store by hand (`RunFilter/<store>`, then `StatusFilter/<store>`).
2. Then empty `Orange5FilterAPI` in the old service (its filter timer stops), give the new one the time, and point
   `ServiceApiUrl` of FilterApp and ClientWeb at this server.
3. Rollback: put the old values back (FilterApp included) and `docker compose ... down filter-service`. The SQL Server
   table is left as it was at the transfer: stores installed or reinstalled since then exist only in `filters.store` and
   have to be copied back by hand (the transfer tool copies one way only).

The container runs as the non-root `app` user, stops cleanly on `docker stop` (SIGTERM, 60 s grace), writes its logs to
the console and to the `filter-logs` volume. Without Docker, `dotnet FurnitureWorker.FilterHost.dll` under a systemd unit
works the same way; the service no longer depends on Windows.

## Local check

`tools/filter-sandbox/run-docker.sh` runs this image end to end against PostgreSQL (migrated by the image's own
`migrate`), a stub BigCommerce and a stub WebDAV, all in Docker, with nothing real.
