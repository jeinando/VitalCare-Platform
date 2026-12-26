# Infrastructure

- `local/docker-compose.yml`: PostgreSQL for local development (`docker compose -f infra/local/docker-compose.yml up -d`).
- `azure/`: Bicep templates for staging and production (TEC-03, ADR-007).
  - `main.bicep`: one environment (network, PostgreSQL, Key Vault, Blob Storage, App Service), with `staging.bicepparam` and `production.bicepparam`.
  - `budget.bicep`: the monthly subscription budget and its alerts.
  - `.github/workflows/infra.yml` deploys `main.bicep` to staging on every infrastructure change merged to `main`. To deploy production, run it by hand with the production option (`gh workflow run infra.yml -f production=true`) and approve the deployment; staging is deployed first.

## One-time Azure setup

Run these as the subscription owner, before the first merge that touches `infra/azure/`.

1. Create the resource groups:

   ```bash
   az group create --name rg-vitalcare-staging --location centralus
   az group create --name rg-vitalcare-production --location centralus
   ```

2. Create the deployment identity for GitHub Actions (an app registration with OIDC federated credentials, no client secret):

   ```bash
   app_id=$(az ad app create --display-name github-vitalcare-infra --query appId -o tsv)
   az ad sp create --id "$app_id"
   for env in staging production; do
     az ad app federated-credential create --id "$app_id" --parameters "{
       \"name\": \"github-$env\",
       \"issuer\": \"https://token.actions.githubusercontent.com\",
       \"subject\": \"repo:jeinando@193164271/VitalCare-Platform@1473642552:environment:$env\",
       \"audiences\": [\"api://AzureADTokenExchange\"]
     }"
     # Contributor creates the resources; Role Based Access Control Administrator lets the
     # template grant the API's managed identity access to Key Vault and Storage.
     for role in Contributor "Role Based Access Control Administrator"; do
       az role assignment create --assignee "$app_id" --role "$role" \
         --scope "$(az group show --name rg-vitalcare-$env --query id -o tsv)"
     done
   done
   ```

   GitHub puts the numeric owner and repository IDs in the subject, and Azure compares it exactly. If the login fails with `AADSTS700213`, copy the subject from the error in the workflow log.

3. In GitHub, create the `staging` and `production` environments. Add a required reviewer to `production`. In each environment, set:
   - variables `AZURE_CLIENT_ID` (the `app_id` above), `AZURE_TENANT_ID` and `AZURE_SUBSCRIPTION_ID`;
   - secret `POSTGRES_ADMIN_PASSWORD`, a different generated password per environment (for example `openssl rand -base64 32`).

4. Deploy the budget (the email address stays out of the repository):

   ```bash
   az deployment sub create --location centralus --template-file infra/azure/budget.bicep \
     --parameters contactEmails='["you@example.com"]'
   ```

The template copies the PostgreSQL administrator password to Key Vault (`postgres-admin-password`). The application roles of ADR-009 and their passwords are created when the deployment applies the migrations (TEC-04).
