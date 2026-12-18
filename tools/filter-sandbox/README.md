# Filter sandbox

Runs the .NET 10 filter-only service (`Worker/FurnitureWorker.FilterHost`) end to end on one machine, with nothing real:

- PostgreSQL 17 in Docker with throwaway passwords: the service's own `migrate` command creates schema `filters`, then one
  sample store goes into `filters.store` and the service connects as a login in role `filters_worker` (no SQL Server at all);
- a stub BigCommerce REST API (read-only catalog: 5 categories, 2 brands, 7 products) and a stub WebDAV
  (`FilterSandbox`, the same stubs as `FurnitureService.Checks`);
- the service, pointed at the stub API by `Worker:Sandbox:BigCommerceApiBaseUrl` (BcApi accepts loopback addresses only).

```bash
tools/filter-sandbox/run.sh      # needs docker, dotnet 10, curl, python3
```

It calls `GetFilterDomains`, `StatusFilter`, `RunFilter`, waits for the run to end, prints the run report saved in
`filters.store` and lists the files the store's WebDAV received (`out/dav/content/OrangeFilters/...`). Expected: the new
`feeds/` set and, because the sample store has `legacy_files = true`, the old `Category/*.json`, `AllProducts/ProductsViewAll.json`,
`AllProducts/stats.json` and `Category/settings.json`; no write to the store's REST API; `GetBoxes` answers 404.

No connection string, WebDAV account, BigCommerce token or script manager from the repository is used.

## In Docker (the Linux image)

`./run-docker.sh` does the same with the service in its Linux container (`deploy/filter-service/Dockerfile`): PostgreSQL,
the stubs and the service all run in Docker; the migration runs as a one-off container of the same image (`docker-compose.yml`), the settings file is mounted read-only, and at the end
the script checks that the worker login is denied a token update, and the service is stopped with SIGTERM. Behind a TLS-inspecting proxy set `CA_BUNDLE=<proxy CA file>`.

`KEEP=1 ./run-docker.sh` leaves PostgreSQL, the stubs and the service running after the check, on
`http://127.0.0.1:5080` (`PORT=...` to change); `./run-docker.sh stop` stops and removes them. Both scripts run on Linux
and macOS.
