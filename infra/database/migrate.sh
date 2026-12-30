#!/bin/sh
# Creates the database roles (ADR-009) and applies the pending migrations. Safe to run again.
# Runs in the migrations container in Azure and in CI. Expects roles.sql next to it.
# Usage: migrate.sh <migrations.sql.gz>
# Environment: PGHOST, PGDATABASE, PGUSER and PGPASSWORD of the administrator, and APP_PASSWORD.
set -eu

: "${APP_PASSWORD:?is required}"
export PGOPTIONS='--client-min-messages=warning'

# The migrator password is new on every run and never leaves this script.
MIGRATOR_PASSWORD=$(head -c 32 /dev/urandom | base64)
export MIGRATOR_PASSWORD

echo 'Creating the roles'
psql --no-psqlrc --quiet --set ON_ERROR_STOP=1 --file "$(dirname "$0")/roles.sql"
psql --no-psqlrc --quiet --set ON_ERROR_STOP=1 <<'SQL'
\getenv migrator_password MIGRATOR_PASSWORD
\getenv app_password APP_PASSWORD
ALTER ROLE vitalcare_migrator PASSWORD :'migrator_password';
ALTER ROLE vitalcare_app PASSWORD :'app_password';
SQL

echo 'Applying the migrations'
gunzip -c "$1" > /tmp/migrations.sql
PGUSER=vitalcare_migrator PGPASSWORD=$MIGRATOR_PASSWORD \
  psql --no-psqlrc --quiet --set ON_ERROR_STOP=1 --file /tmp/migrations.sql
echo 'Done'
