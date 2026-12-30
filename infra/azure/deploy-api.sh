#!/usr/bin/env bash
# Deploys the published API to one environment and checks that it works, after its migrations are applied.
# Usage: deploy-api.sh <staging|production> <api.zip>
set -euo pipefail

group=rg-vitalcare-$1
name=$(az deployment group show --resource-group "$group" --name main \
  --query properties.outputs.apiName.value --output tsv)

# App Service caches Key Vault values for up to a day. The migrations have just set the password that is
# in Key Vault, so read it again before the new version starts.
id=$(az webapp show --resource-group "$group" --name "$name" --query id --output tsv)
az rest --method post --output none \
  --url "https://management.azure.com$id/config/configreferences/appsettings/refresh?api-version=2022-03-01"

az webapp deploy --resource-group "$group" --name "$name" --type zip --src-path "$2" --output none

host=$(az webapp show --resource-group "$group" --name "$name" --query defaultHostName --output tsv)
echo "Checking https://$host/health"
curl --fail --silent --show-error --max-time 30 --retry 20 --retry-delay 10 --retry-max-time 300 --retry-all-errors \
  "https://$host/health"
echo
