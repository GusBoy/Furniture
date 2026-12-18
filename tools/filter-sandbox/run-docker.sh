#!/usr/bin/env bash
# The same end-to-end run as run.sh, with the filter service in its Linux container (deploy/filter-service/Dockerfile):
# PostgreSQL (schema "filters", migrated by the service's own "migrate" command), stub BigCommerce + WebDAV and the service
# all in Docker. Nothing real is used: throwaway passwords (never printed), one sample store, stub endpoints.
# Needs: docker with compose, curl, python3. Linux and macOS.
# KEEP=1 leaves everything running at the end (service on http://127.0.0.1:$PORT); "run-docker.sh stop" stops it.
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
repo="$(cd "$here/../.." && pwd)"
out="$here/out"
export PORT="${PORT:-5080}"
key="sandbox-client-key"; login="owner@example.test"; store="sandbox1"
dc() { docker compose -f "$here/docker-compose.yml" "$@"; }
if [ "${1:-}" = stop ]; then SANDBOX_PG_PASSWORD=- dc down -v --remove-orphans; exit; fi

if curl -s -o /dev/null "http://127.0.0.1:$PORT/"; then echo "port $PORT is in use; set PORT=..." >&2; exit 1; fi
rm -rf "$out" && mkdir -p "$out/config"
rnd() { head -c 12 /dev/urandom | od -An -tx1 | tr -d ' \n'; }
export SANDBOX_PG_PASSWORD="Sbx-$(rnd)" SANDBOX_WORKER_PASSWORD="Sbw-$(rnd)"   # throwaway, never printed

echo "== images"
build() {   # behind a TLS-inspecting proxy, HTTPS_PROXY and CA_BUNDLE (the proxy's CA file) are passed to the build
  local args=(--network host -q -f "$1" -t "$2")
  [ -n "${HTTPS_PROXY:-}" ] && args+=(--build-arg "HTTPS_PROXY=$HTTPS_PROXY" --build-arg "NO_PROXY=${NO_PROXY:-}")
  [ -n "${CA_BUNDLE:-}" ] && args+=(--secret "id=ca,src=$CA_BUNDLE")
  DOCKER_BUILDKIT=1 docker build "${args[@]}" "$repo" >/dev/null && echo "built $2"
}
build "$repo/deploy/filter-service/Dockerfile" orange5/filter-service:sandbox
build "$here/Dockerfile" orange5/filter-sandbox-fakes:local

cleanup() { dc down -v --remove-orphans >/dev/null 2>&1 || true; }
cleanup
[ "${KEEP:-0}" = 1 ] || trap cleanup EXIT

echo "== settings file for the legacy filter code (sandbox values only), mounted read-only"
cat > "$out/config/FurnitureWorker.FilterHost.dll.config" <<XML
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <appSettings>
    <add key="ExportBigCommercePause" value="0" />
    <add key="BigcommerceSettingsTopFolderName" value="OrangeFilters" />
    <add key="Orange5FilterAPI" value="" />
    <add key="SecretKeyToRunFurnitureService" value="$key" />
    <add key="ServiceApiUrl" value="http://localhost:8080/" />
  </appSettings>
</configuration>
XML
chmod 644 "$out/config/FurnitureWorker.FilterHost.dll.config"

echo "== PostgreSQL + stubs (docker)"
dc up -d --wait postgres >/dev/null 2>&1
dc up -d fakes >/dev/null 2>&1
psql() { dc exec -T postgres psql -v ON_ERROR_STOP=1 -U postgres -d orange5 -qAt "$@"; }
echo "== migrate (the service image's own command, owner connection for this run only)"
dc run --rm --no-deps -e "ConnectionStrings__FiltersOwner=Host=postgres;Database=orange5;Username=postgres;Password=$SANDBOX_PG_PASSWORD;Gss Encryption Mode=Disable" \
  filter-service migrate 2>&1 | grep -v -i password
echo "migrations again (must be up to date):"
dc run --rm --no-deps -e "ConnectionStrings__FiltersOwner=Host=postgres;Database=orange5;Username=postgres;Password=$SANDBOX_PG_PASSWORD;Gss Encryption Mode=Disable" \
  filter-service migrate --dry-run 2>&1 | grep -v -i password
psql -c "CREATE ROLE of_filter_worker LOGIN PASSWORD '$SANDBOX_WORKER_PASSWORD' IN ROLE filters_worker"
for i in $(seq 1 30); do [ -f "$out/endpoints.json" ] && break; sleep 1; done
j() { python3 -c "import json;print(json.load(open('$out/endpoints.json'))['$1'])"; }
export SANDBOX_REST_URL="$(j restBaseUrl)"
psql -c "INSERT INTO filters.store (settings_id, store_id, name, domain, client_id, access_token, web_dav_user, web_dav_token,
  web_dav_path, logins, user_email) VALUES (gen_random_uuid(), '$store', 'Sandbox Store', 'sandbox.example.test', '',
  'sandbox-token', '$(j webDavUser)', '$(j webDavPassword)', '$(j webDavPath)', '$login', '$login')"

echo "== filter service (container)"
dc up -d filter-service >/dev/null 2>&1
base="http://127.0.0.1:$PORT"
for i in $(seq 1 60); do curl -fs "$base/health/ready" >/dev/null 2>&1 && break; sleep 1; done
call() { curl -s -H "Client_Id: $key" -H "login: $login" "$base/api/Work/$1"; echo; }
echo "runs as: $(dc exec -T filter-service id -un) on $(dc exec -T filter-service sh -c '. /etc/os-release; echo $PRETTY_NAME')"
echo "health/ready: $(curl -s -o /dev/null -w '%{http_code}' $base/health/ready)"
echo "GetBoxes (furniture route, must be 404): $(curl -s -o /dev/null -w '%{http_code}' -X POST $base/api/Work/GetBoxes)"
echo "GetFilterDomains: $(call GetFilterDomains)"
echo "StatusFilter before: $(call "StatusFilter/$store")"
echo "RunFilter: $(call "RunFilter/$store")"
echo "StatusFilter during: $(call "StatusFilter/$store")"
for i in $(seq 1 60); do call "StatusFilter/$store" | grep -q "Not running" && break; sleep 1; done
sleep 2
echo "StatusFilter after: $(call "StatusFilter/$store")"
echo "== run result in PostgreSQL (filters.store)"
psql -c "SELECT concat('last_sync=', last_sync, ' current_status=[', current_status, '] last_run_report=', left(last_run_report, 400)) FROM filters.store"
echo "== the worker login may not touch the token (must be denied)"
dc exec -T -e "PGPASSWORD=$SANDBOX_WORKER_PASSWORD" postgres psql -h 127.0.0.1 -U of_filter_worker -d orange5 -qAt \
  -c "UPDATE filters.store SET access_token = 'x'" 2>&1 | sed 's/^/  /' || true
echo "== files on the store's WebDAV"
( cd "$out/dav" 2>/dev/null && find . -type f | sort | while read -r f; do printf '%s\t%s\n' "$(wc -c < "$f" | tr -d ' ')" "$f"; done ) || echo "(none)"
echo "== writes to the store's REST API (must be empty)"
cat "$out/rest-writes.log" 2>/dev/null || true
echo "== service log (errors only)"
dc logs --no-color filter-service 2>&1 | grep -iE '\|(ERROR|FATAL)\||exception' | head -20 || true
if [ "${KEEP:-0}" = 1 ]; then
  echo "== left running (KEEP=1)"
  echo "  $base/health/ready"
  echo "  curl -H 'Client_Id: $key' -H 'login: $login' $base/api/Work/GetFilterDomains"
  echo "  filter files: $out/dav/content/OrangeFilters/"
  echo "  stop: $here/run-docker.sh stop"
  exit 0
fi
dc stop -t 30 filter-service >/dev/null 2>&1
echo "stopped by SIGTERM: $(dc logs --no-color filter-service 2>&1 | grep -c 'Application is shutting down') shutdown line(s)"
