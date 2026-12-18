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

## Settings

The legacy filter code still reads its settings with `ConfigurationManager`, so the service needs the prepared copy of the
old `FurnitureService.exe.config`, as before (keys stay where they are until phase F4):

```bash
dotnet Worker/FurnitureWorker.FilterHost/bin/Release/net10.0/FurnitureWorker.FilterHost.dll --prepare-config <FurnitureService.exe.config>
mkdir -p deploy/filter-service/config && cp <that output> deploy/filter-service/config/FurnitureWorker.FilterHost.dll.config
```

The file is mounted read-only at `/app/FurnitureWorker.FilterHost.dll.config`. Keys the service uses: `AshleySql`
(a SQL login; Windows authentication does not work from a Linux container), `ExportBigCommercePause`,
`BigcommerceSettingsTopFolderName`, `Orange5FilterAPI` (StartFilter's time; empty = never), `SecretKeyToRunFurnitureService`
(the Work API key). `ServiceApiUrl` is overridden: the container always listens on 8080. Any `Worker__*` environment
variable overrides the file.

## Run beside the old Windows service

```bash
FILTER_PORT=8080 docker compose -f deploy/filter-service/docker-compose.yml up -d --build
curl -fs http://localhost:8080/health/ready
```

1. Start it with `Orange5FilterAPI` empty and check one store by hand (`RunFilter/<store>`, then `StatusFilter/<store>`).
2. Then empty `Orange5FilterAPI` in the old service (its filter timer stops), give the new one the time, and point
   `ServiceApiUrl` of FilterApp and ClientWeb at this server.
3. Rollback: put the old values back and `docker compose ... down`.

The container runs as the non-root `app` user, stops cleanly on `docker stop` (SIGTERM, 60 s grace), writes its logs to
the console and to the `filter-logs` volume. Without Docker, `dotnet FurnitureWorker.FilterHost.dll` under a systemd unit
works the same way; the service no longer depends on Windows.

## Local check

`tools/filter-sandbox/run-docker.sh` runs this image end to end against SQL Server, a stub BigCommerce and a stub WebDAV,
all in Docker, with nothing real.
