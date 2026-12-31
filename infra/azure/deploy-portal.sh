#!/usr/bin/env bash
# Builds the client portal for one environment, deploys it and checks that it can call the API.
# Runs after main.bicep and the API are deployed, with the web dependencies installed.
# Usage: deploy-portal.sh <staging|production>
set -euo pipefail

group=rg-vitalcare-$1
portal=$(cd "$(dirname "$0")/../../web/apps/portal" && pwd)

output() {
  az deployment group show --resource-group "$group" --name main --query "properties.outputs.$1.value" --output tsv
}
api_origin=https://$(output apiHost)
portal_origin=https://$(output portalHost)
portal_name=$(output portalName)

cd "$portal"
VITE_API_URL=$api_origin pnpm build
# The Content Security Policy only lets the portal call this environment's API.
sed -i "s|__API_ORIGIN__|$api_origin|" dist/staticwebapp.config.json

SWA_CLI_DEPLOYMENT_TOKEN=$(az staticwebapp secrets list --resource-group "$group" --name "$portal_name" \
  --query properties.apiKey --output tsv)
export SWA_CLI_DEPLOYMENT_TOKEN
# "production" is the site's main slot, in both environments.
npx --yes @azure/static-web-apps-cli@2.1.0 deploy dist --env production

check() {
  curl --fail --silent --show-error --max-time 30 --retry 10 --retry-delay 10 --retry-all-errors "$@"
}
echo "Checking $portal_origin"
check --dump-header - --output /dev/null "$portal_origin" | grep -iF "connect-src 'self' $api_origin;"
echo "Checking that the API accepts the portal's origin"
check --dump-header - --output /dev/null --header "Origin: $portal_origin" "$api_origin/catalog/services" \
  | grep -iF "access-control-allow-origin: $portal_origin"
