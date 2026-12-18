#!/usr/bin/env bash
# Loads an export of the old SQL Server table FilterAppSettingsBigCommerce (CSV with a header row) into filters.store.
#   PSQL="docker compose -f deploy/filter-service/docker-compose.yml exec -T postgres psql -U postgres -d orange5" \
#     deploy/filter-service/postgres/load-stores.sh export.csv            # REPLACE=1 empties filters.store first
# The export: SELECT * FROM FilterAppSettingsBigCommerce, saved as CSV with headers (SSMS: Options > Query Results >
# Results to Grid > "Include column headers" and "Quote strings containing list separators"). Columns are matched by
# header name, case-insensitively; SkipCategories, LegacyFiles and LastRunReport may be missing (older databases).
# NULL or empty cells become NULL. One record per store, the same one the old code picked (latest LastSync, then
# SettingsId); the other rows of that store are skipped and counted. All in one transaction; prints counts, no values.
# The file holds store tokens and WebDAV passwords: keep it off git and delete it after the load.
set -euo pipefail
csv="${1:?usage: load-stores.sh <export.csv>}"
known=" settingsid name domain clientid storeid accesstoken webdavuser webdavtoken webdavpath dontloadproductsfromsubcats
 dontaddcatstofilter logins filterlist userid useremail currentstatus lastsync skipcategories legacyfiles lastrunreport "
header="$(head -n1 "$csv" | sed 's/^\xEF\xBB\xBF//; s/\r$//' | tr 'A-Z' 'a-z' | tr -d '"[] ')"
IFS=',' read -ra names <<< "$header"
cols=""
for n in "${names[@]}"; do
  [[ "$known" == *" $n "* || "$known" == *" $n"$'\n'* ]] || { echo "unknown column in the header: $n" >&2; exit 2; }
  cols="$cols${cols:+, }$n"
done
for need in settingsid storeid; do [[ ",$header," == *",$need,"* ]] || { echo "the header has no $need" >&2; exit 2; }; done
t() { echo "nullif($1, '')"; }
b() { echo "coalesce(CASE lower($(t "$1")) WHEN '1' THEN true WHEN 'true' THEN true WHEN '0' THEN false WHEN 'false' THEN false END, $2)"; }

{
cat <<SQL
\\set ON_ERROR_STOP on
BEGIN;
CREATE TEMP TABLE stage (settingsid text, name text, domain text, clientid text, storeid text, accesstoken text,
  webdavuser text, webdavtoken text, webdavpath text, dontloadproductsfromsubcats text, dontaddcatstofilter text,
  logins text, filterlist text, userid text, useremail text, currentstatus text, lastsync text, skipcategories text,
  legacyfiles text, lastrunreport text) ON COMMIT DROP;
COPY stage ($cols) FROM STDIN WITH (FORMAT csv, HEADER true, NULL 'NULL');
SQL
sed 's/^\xEF\xBB\xBF//; s/\r$//' "$csv"; [ -n "$(tail -c1 "$csv")" ] && echo
cat <<SQL
\\.
$( [ "${REPLACE:-0}" = 1 ] && echo "DELETE FROM filters.store;" )
DO \$\$ BEGIN
  IF EXISTS (SELECT FROM filters.store) THEN
    RAISE EXCEPTION 'filters.store is not empty; run with REPLACE=1 to load over it';
  END IF;
END \$\$;
INSERT INTO filters.store (settings_id, store_id, name, domain, client_id, access_token, web_dav_user, web_dav_token,
  web_dav_path, dont_load_products_from_sub_cats, dont_add_cats_to_filter, logins, filter_list, user_id, user_email,
  current_status, last_sync, skip_categories, legacy_files, last_run_report)
SELECT DISTINCT ON (coalesce($(t storeid), settingsid))
  settingsid::uuid, $(t storeid), name, domain, clientid, accesstoken, webdavuser, webdavtoken, webdavpath,
  $(b dontloadproductsfromsubcats false), $(b dontaddcatstofilter false), logins, filterlist, userid, useremail,
  currentstatus, $(t lastsync)::timestamp, skipcategories, $(b legacyfiles true), lastrunreport
FROM stage
ORDER BY coalesce($(t storeid), settingsid), $(t lastsync)::timestamp DESC NULLS LAST, settingsid;
SELECT format('rows in the file: %s; stores loaded: %s; older duplicate rows skipped: %s; records without a store id: %s',
  (SELECT count(*) FROM stage), (SELECT count(*) FROM filters.store),
  (SELECT count(*) FROM stage) - (SELECT count(*) FROM filters.store),
  (SELECT count(*) FROM filters.store WHERE store_id IS NULL));
COMMIT;
SQL
} | ${PSQL:-psql} -q -At -v ON_ERROR_STOP=1
