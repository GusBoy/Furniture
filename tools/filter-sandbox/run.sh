#!/usr/bin/env bash
# Runs the .NET 10 filter-only service (Worker/FurnitureWorker.FilterHost) end to end on this machine, with nothing real:
# PostgreSQL in Docker (throwaway passwords, schema "filters" migrated by the service's own migrate command), one sample store, a stub BigCommerce REST API and a stub WebDAV (FilterSandbox).
# Then: StatusFilter, RunFilter, wait, StatusFilter, and list the files the store's WebDAV received (out/dav/).
# Needs: docker, dotnet 10, curl. No repository secret, live store, database or script manager is used.
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
repo="$(cd "$here/../.." && pwd)"
out="$here/out"
port="${PORT:-5080}"
key="sandbox-client-key"
login="owner@example.test"
store="sandbox1"
export DOTNET_CLI_TELEMETRY_OPTOUT=1

if curl -s -o /dev/null "http://127.0.0.1:$port/"; then echo "port $port is in use; set PORT=..." >&2; exit 1; fi
rm -rf "$out" && mkdir -p "$out"
rnd() { head -c 12 /dev/urandom | od -An -tx1 | tr -d ' \n'; }
pw="Sbx-$(rnd)"; wpw="Sbw-$(rnd)"   # throwaway, never printed
pg="Host=127.0.0.1;Port=15432;Database=orange5;Gss Encryption Mode=Disable"

echo "== build"
dotnet build "$repo/Worker/FurnitureWorker.FilterHost/FurnitureWorker.FilterHost.csproj" -c Release -v q -nologo | tail -1
dotnet build "$here/FilterSandbox/FilterSandbox.csproj" -c Release -v q -nologo | tail -1
bin="$repo/Worker/FurnitureWorker.FilterHost/bin/Release/net10.0"

echo "== PostgreSQL (docker)"
docker rm -f filter-sandbox-pg >/dev/null 2>&1 || true
docker run -d --name filter-sandbox-pg -e POSTGRES_DB=orange5 -e "POSTGRES_PASSWORD=$pw" -p 127.0.0.1:15432:5432 \
  postgres:17-alpine >/dev/null
psql() { docker exec -i filter-sandbox-pg psql -v ON_ERROR_STOP=1 -U postgres -d orange5 -qAt "$@"; }
for i in $(seq 1 60); do docker exec filter-sandbox-pg pg_isready -U postgres -d orange5 >/dev/null 2>&1 && break; sleep 1; done
sleep 1
( cd "$bin" && ConnectionStrings__FiltersOwner="$pg;Username=postgres;Password=$pw" dotnet FurnitureWorker.FilterHost.dll migrate )
psql -c "CREATE ROLE of_filter_worker LOGIN PASSWORD '$wpw' IN ROLE filters_worker"

echo "== stub BigCommerce + WebDAV"
dotnet "$here/FilterSandbox/bin/Release/net10.0/FilterSandbox.dll" "$out" > "$out/sandbox.log" 2>&1 &
sandbox=$!
for i in $(seq 1 30); do [ -f "$out/endpoints.json" ] && break; sleep 1; done
j() { python3 -c "import json,sys;print(json.load(open('$out/endpoints.json'))['$1'])"; }
rest="$(j restBaseUrl)"; davPath="$(j webDavPath)"; davUser="$(j webDavUser)"; davPw="$(j webDavPassword)"

psql -c "INSERT INTO filters.store (settings_id, store_id, name, domain, client_id, access_token, web_dav_user, web_dav_token,
  web_dav_path, logins, user_email) VALUES (gen_random_uuid(), '$store', 'Sandbox Store', 'sandbox.example.test', '',
  'sandbox-token', '$davUser', '$davPw', '$davPath', '$login', '$login')"

echo "== settings file for the legacy filter code (sandbox values only)"
cat > "$bin/FurnitureWorker.FilterHost.dll.config" <<XML
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <appSettings>
    <add key="ExportBigCommercePause" value="0" />
    <add key="BigcommerceSettingsTopFolderName" value="OrangeFilters" />
    <add key="Orange5FilterAPI" value="" />
    <add key="SecretKeyToRunFurnitureService" value="$key" />
    <add key="ServiceApiUrl" value="http://127.0.0.1:$port/" />
  </appSettings>
</configuration>
XML

echo "== filter service"
( cd "$bin" && ASPNETCORE_ENVIRONMENT=Production ConnectionStrings__Filters="$pg;Username=of_filter_worker;Password=$wpw" Worker__ApiUrl="http://127.0.0.1:$port/" Worker__ClientKey="$key" \
  Worker__Sandbox__BigCommerceApiBaseUrl="$rest" exec dotnet FurnitureWorker.FilterHost.dll > "$out/service.log" 2>&1 ) &
service=$!
cleanup() { kill $service $sandbox 2>/dev/null || true; docker rm -f filter-sandbox-pg >/dev/null 2>&1 || true; }
trap cleanup EXIT
for i in $(seq 1 30); do curl -fs "http://127.0.0.1:$port/health/ready" >/dev/null 2>&1 && break; sleep 1; done
call() { curl -s -H "Client_Id: $key" -H "login: $login" "http://127.0.0.1:$port/api/Work/$1"; echo; }

echo "health/ready: $(curl -s -o /dev/null -w '%{http_code}' http://127.0.0.1:$port/health/ready)"
echo "GetBoxes (furniture route, must be 404): $(curl -s -o /dev/null -w '%{http_code}' -X POST http://127.0.0.1:$port/api/Work/GetBoxes)"
echo "GetFilterDomains: $(call GetFilterDomains)"
echo "StatusFilter before: $(call "StatusFilter/$store")"
echo "RunFilter: $(call "RunFilter/$store")"
echo "StatusFilter during: $(call "StatusFilter/$store")"
for i in $(seq 1 60); do call "StatusFilter/$store" | grep -q "Not running" && break; sleep 1; done
sleep 2
echo "StatusFilter after: $(call "StatusFilter/$store")"
echo "== run result in PostgreSQL (filters.store)"
psql -c "SELECT concat('last_sync=', last_sync, ' current_status=[', current_status, '] last_run_report=', left(last_run_report, 400)) FROM filters.store"
echo "== files on the store's WebDAV"
( cd "$out/dav" 2>/dev/null && find . -type f | sort | while read -r f; do printf '%s\t%s\n' "$(wc -c < "$f" | tr -d ' ')" "$f"; done ) || echo "(none)"
echo "== writes to the store's REST API (must be empty)"
cat "$out/rest-writes.log" 2>/dev/null || true
