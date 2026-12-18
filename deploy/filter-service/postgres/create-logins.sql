-- Login roles for the filters schema, after the first "migrate" (it creates the group roles filters_owner,
-- filters_worker, filters_app, filters_contacts). Idempotent; passwords come in as psql variables, never in this file:
--   psql "host=... dbname=orange5 user=postgres" -v worker_password=... -v app_password=... -f create-logins.sql
\set ON_ERROR_STOP on

-- The filter service (Linux): reads stores, writes run results.
SELECT format('CREATE ROLE of_filter_worker LOGIN PASSWORD %L IN ROLE filters_worker', :'worker_password')
WHERE NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'of_filter_worker') \gexec

-- FilterApp (install/uninstall callbacks): inserts, refreshes and deletes store records.
SELECT format('CREATE ROLE of_filter_app LOGIN PASSWORD %L IN ROLE filters_app', :'app_password')
WHERE NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'of_filter_app') \gexec

-- The analytics console reads owner contacts (store, name, domain, e-mail; never tokens) once analytics is migrated.
SELECT 'GRANT filters_contacts TO analytics_admin'
WHERE EXISTS (SELECT FROM pg_roles WHERE rolname = 'analytics_admin') \gexec
