#!/bin/sh
# Runs once, when the PostgreSQL data volume is empty.
set -e

create_service_database() {
  service="$1"
  owner_password="$2"
  app_password="$3"

  psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname postgres \
    -v owner="${service}_owner" -v app="${service}_app" -v db="${service}db" \
    -v owner_password="$owner_password" -v app_password="$app_password" <<'SQL'
CREATE ROLE :"owner" LOGIN PASSWORD :'owner_password';
CREATE ROLE :"app" LOGIN PASSWORD :'app_password';
CREATE DATABASE :"db" OWNER :"owner";
REVOKE ALL ON DATABASE :"db" FROM PUBLIC;
GRANT CONNECT ON DATABASE :"db" TO :"app";
SQL

  psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "${service}db" \
    -v owner="${service}_owner" -v app="${service}_app" <<'SQL'
ALTER SCHEMA public OWNER TO :"owner";
REVOKE ALL ON SCHEMA public FROM PUBLIC;
GRANT USAGE ON SCHEMA public TO :"app";
ALTER DEFAULT PRIVILEGES FOR ROLE :"owner" IN SCHEMA public
  GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO :"app";
ALTER DEFAULT PRIVILEGES FOR ROLE :"owner" IN SCHEMA public
  GRANT USAGE, SELECT ON SEQUENCES TO :"app";
SQL
}

create_service_database parking "${PARKING_OWNER_PASSWORD:?}" "${PARKING_APP_PASSWORD:?}"
create_service_database psp "${PSP_OWNER_PASSWORD:?}" "${PSP_APP_PASSWORD:?}"
create_service_database bank "${BANK_OWNER_PASSWORD:?}" "${BANK_APP_PASSWORD:?}"
