# ADR-007: Azure as the cloud provider

**Status**: Accepted · **Date**: 2026-11-26 · **Deciders**: Jacob Tellez

## Context

The API, the client portal and admin panel (ADR-006), PostgreSQL, file storage for receipts and quote PDFs, and secrets need a host. One person operates everything, so managed backups, patching and monitoring matter more than the lowest possible price. The public Next.js site already targets Vercel.

## Decision drivers

- First-class support for ASP.NET Core and static web app deployments.
- Managed PostgreSQL with automatic backups and encryption at rest.
- A secrets store and managed identities, so no credentials live in code or config files.
- Simple CI/CD from GitHub.

## Considered options

| Option | Pros | Cons |
| --- | --- | --- |
| Azure | Native .NET tooling, managed PostgreSQL, Key Vault, managed identities, GitHub Actions integration | Costs grow if resources are oversized; needs budget alerts |
| AWS | Broadest service catalog | Less natural fit for .NET tooling; more setup for one person |
| VPS with Docker | Lowest monthly cost | Backups, OS patching, TLS and hardening are all manual; higher security risk |

## Decision

Host the platform on **Azure**, with the public site staying on Vercel:

| Component | Azure service |
| --- | --- |
| Backend API | Azure App Service (Linux) |
| Client portal and admin panel | Azure Static Web Apps, one per subdomain |
| Database | Azure Database for PostgreSQL, Flexible Server |
| Receipts and quote PDFs | Azure Blob Storage, private containers |
| Secrets and encryption keys | Azure Key Vault, accessed through managed identity |
| Logs, metrics, alerts | Application Insights and Azure Monitor |
| Transactional email | Azure Communication Services (or an external email provider) |
| Push notifications | Firebase Cloud Messaging, called from the API |

Rules: infrastructure defined as code (Bicep), two environments (staging and production), budget alerts from the first day, and the region chosen after confirming that every service is available there.

Environment layout (TEC-03):

- **Region**: Central US, which offers every service above and granted the App Service quota (East US 2 did not, for a new subscription).
- **Subscription**: one subscription with one resource group per environment (`rg-vitalcare-staging`, `rg-vitalcare-production`). Both environments use the same templates and tiers.
- **Network**: PostgreSQL has no public endpoint. It sits in a delegated subnet of the environment's virtual network, and the API reaches it through App Service VNet integration. A third subnet holds the short-lived container that applies the migrations (ADR-009). Key Vault and Blob Storage keep public endpoints, guarded by Entra ID role-based access only (no access keys).
- **Database credentials**: the roles of ADR-009 keep password authentication; the API's password lives in Key Vault and reaches the API as a Key Vault reference, resolved with its managed identity.
- **Deployment**: a GitHub Actions workflow signs in to Azure with OIDC (federated identity, no stored credentials) and deploys staging on every infrastructure, backend or portal change: first the templates, then the migrations, then the API, then the portal. It fails if `/health` does not answer, and `/health` checks that the API can log in to its database. Production is deployed only from a manual run that asks for it, after staging and a manual approval.
- **Client portal**: the Free tier of Static Web Apps. App Service handles CORS and allows only the portal's origin; the deployment fails if the portal's origin is not accepted.
- **Budget**: US$75 a month for the whole subscription, with email alerts at 50%, 80% and 100%.

## Consequences

- Positive: backups, patching and TLS certificates are managed by the platform.
- Positive: Key Vault and managed identities remove passwords from configuration.
- Negative: data is stored outside Costa Rica (no Azure region in the country); the privacy policy and consent must disclose the international transfer under Law 8968.
- Negative: costs must be watched; start on the smallest tiers and scale only with real usage.
