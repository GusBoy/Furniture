# filter-store-transfer

Copies the filter store records from SQL Server (`FilterAppSettingsBigCommerce`) to PostgreSQL (`filters.store`, AD-F6).
It does not run on its own and nobody has run it on the production databases.

## What it copies

- One record per store: the row the filter generator used on SQL Server (`FilterAppSettingsSql.SelectAllOnePerStore`, the most
  recently synchronised one). Older duplicate rows are counted and left out; in PostgreSQL `store_id` is unique.
- A new store: every column, the run columns too (status, report, last sync).
- A store PostgreSQL already has: every column except the run columns. Once the new filter service runs on PostgreSQL, its runs
  are newer than what SQL Server holds.
- A store that is gone from SQL Server (an uninstall in the old app): kept, unless `--delete-missing` is given.

All writes of one run are one transaction.

## How to run

```sh
export ConnectionStrings__FilterAppSqlServer='…'   # read access to the old database is enough
export ConnectionStrings__FiltersOwner='…'         # a login in role filters_owner (writes every column)
dotnet run --project tools/filter-store-transfer/FilterStoreTransfer -c Release            # dry run: prints the plan
dotnet run --project tools/filter-store-transfer/FilterStoreTransfer -c Release -- --apply # writes
```

Connection strings come from the environment only (not the command line, which other users of the server can see), and the
tool never prints them, a token, a WebDAV credential or an e-mail: the report names store hashes and counts.

Before the first run: `FilterAppSettingsFeedColumns.sql` must have been run on SQL Server (the tool stops and says so otherwise),
and schema `filters` must exist (`FurnitureWorker.FilterHost migrate`).

## Cutover

Run it as often as needed while the old FilterAppWeb still takes installs on SQL Server. Until the cutover, change the
administrator columns (`SkipCategories`, `LegacyFiles`) in SQL Server: the next run copies them over. Once the BigCommerce app's
callbacks point to the new FilterApp (which writes PostgreSQL), run it a last time with `--delete-missing` and stop.
