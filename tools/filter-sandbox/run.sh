#!/usr/bin/env bash
# Runs the .NET 10 filter-only service (Worker/FurnitureWorker.FilterHost) end to end on this machine, with nothing real:
# SQL Server in Docker (throwaway password), one sample store, a stub BigCommerce REST API and a stub WebDAV (FilterSandbox).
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
pw="Sbx-$(head -c 12 /dev/urandom | od -An -tx1 | tr -d ' \n')"   # throwaway, never printed

echo "== build"
dotnet build "$repo/Worker/FurnitureWorker.FilterHost/FurnitureWorker.FilterHost.csproj" -c Release -v q -nologo | tail -1
dotnet build "$here/FilterSandbox/FilterSandbox.csproj" -c Release -v q -nologo | tail -1
bin="$repo/Worker/FurnitureWorker.FilterHost/bin/Release/net10.0"

echo "== SQL Server (docker)"
docker rm -f filter-sandbox-sql >/dev/null 2>&1 || true
docker run -d --name filter-sandbox-sql -e ACCEPT_EULA=Y -e "MSSQL_SA_PASSWORD=$pw" -p 127.0.0.1:14333:1433 \
  mcr.microsoft.com/mssql/server:2022-latest >/dev/null
sql() { docker exec -i filter-sandbox-sql /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$pw" -b "$@"; }
for i in $(seq 1 60); do sql -Q "SELECT 1" >/dev/null 2>&1 && break; sleep 2; done
sql < "$here/schema.sql" >/dev/null
sql -d FilterSandbox < "$repo/FilterAppSettingsFeedColumns.sql" >/dev/null

echo "== stub BigCommerce + WebDAV"
dotnet "$here/FilterSandbox/bin/Release/net10.0/FilterSandbox.dll" "$out" > "$out/sandbox.log" 2>&1 &
sandbox=$!
for i in $(seq 1 30); do [ -f "$out/endpoints.json" ] && break; sleep 1; done
j() { python3 -c "import json,sys;print(json.load(open('$out/endpoints.json'))['$1'])"; }
rest="$(j restBaseUrl)"; davPath="$(j webDavPath)"; davUser="$(j webDavUser)"; davPw="$(j webDavPassword)"

sql -d FilterSandbox -Q "INSERT INTO FilterAppSettingsBigCommerce (SettingsId, Name, Domain, ClientId, StoreId, AccessToken,
  WebDavUser, WebDavToken, WebDavPath, Logins, UserEmail) VALUES (NEWID(), N'Sandbox Store', N'sandbox.example.test', N'',
  N'$store', N'sandbox-token', N'$davUser', N'$davPw', N'$davPath', N'$login', N'$login')" >/dev/null

echo "== settings file for the legacy filter code (sandbox values only)"
cat > "$bin/FurnitureWorker.FilterHost.dll.config" <<XML
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <appSettings>
    <add key="AshleySql" value="Server=127.0.0.1,14333;Database=FilterSandbox;User Id=sa;Password=$pw;TrustServerCertificate=True;Encrypt=False" />
    <add key="ExportBigCommercePause" value="0" />
    <add key="BigcommerceSettingsTopFolderName" value="OrangeFilters" />
    <add key="Orange5FilterAPI" value="" />
    <add key="SecretKeyToRunFurnitureService" value="$key" />
    <add key="ServiceApiUrl" value="http://127.0.0.1:$port/" />
  </appSettings>
</configuration>
XML

echo "== filter service"
( cd "$bin" && ASPNETCORE_ENVIRONMENT=Production Worker__ApiUrl="http://127.0.0.1:$port/" Worker__ClientKey="$key" \
  Worker__Sandbox__BigCommerceApiBaseUrl="$rest" exec dotnet FurnitureWorker.FilterHost.dll > "$out/service.log" 2>&1 ) &
service=$!
cleanup() { kill $service $sandbox 2>/dev/null || true; docker rm -f filter-sandbox-sql >/dev/null 2>&1 || true; }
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
echo "== run result in the database"
sql -d FilterSandbox -h -1 -W -Q "SET NOCOUNT ON; SELECT CONCAT('LastSync=', LastSync, ' CurrentStatus=[', CurrentStatus, '] LastRunReport=', LEFT(LastRunReport, 400)) FROM FilterAppSettingsBigCommerce"
echo "== files on the store's WebDAV"
( cd "$out/dav" 2>/dev/null && find . -type f -printf '%s\t%p\n' | sort -k2 ) || echo "(none)"
echo "== writes to the store's REST API (must be empty)"
cat "$out/rest-writes.log" 2>/dev/null || true
