#!/usr/bin/env bash
# Applies the migrations to one environment, after main.bicep is deployed to it.
# Fails when the migrations fail, and always deletes the container.
# Usage: run-migrations.sh <staging|production> <migrations.sql>
# Environment: POSTGRES_ADMIN_PASSWORD and POSTGRES_APP_PASSWORD.
set -euo pipefail

export ENVIRONMENT_NAME=$1
group=rg-vitalcare-$ENVIRONMENT_NAME
container=ci-vitalcare-migrations
here=$(dirname "$0")

output() {
  az deployment group show --resource-group "$group" --name main --query "properties.outputs.$1.value" --output tsv
}
state() {
  az container show --resource-group "$group" --name "$container" \
    --query "containers[0].instanceView.currentState.$1" --output tsv
}

POSTGRES_HOST=$(output postgresHost)
POSTGRES_ADMIN_LOGIN=$(output postgresAdminLogin)
# ponytail: one environment variable holds at most 128 KiB, about 1 MB of SQL before compression;
# move the file to Blob Storage if the migrations outgrow it.
MIGRATIONS_GZIP_BASE64=$(gzip -c "$2" | base64 -w0)
export POSTGRES_HOST POSTGRES_ADMIN_LOGIN MIGRATIONS_GZIP_BASE64

cleanup() {
  az container logs --resource-group "$group" --name "$container" || true
  az container delete --resource-group "$group" --name "$container" --yes --output none || true
}
trap cleanup EXIT

az deployment group create --resource-group "$group" --name migrations \
  --parameters "$here/migrations.bicepparam" --output none

for _ in $(seq 60); do
  if [ "$(state state)" = Terminated ]; then
    exit_code=$(state exitCode)
    echo "The migrations container exited with code $exit_code"
    [ "$exit_code" = 0 ]
    exit
  fi
  sleep 5
done
echo '::error::The migrations did not finish in 5 minutes'
exit 1
