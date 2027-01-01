# VitalCare Platform

Web and mobile platform to quote, book, pay for and follow home care services in Costa Rica. It starts with a single provider (VitalCareCR) and is designed to grow into a multi-provider marketplace.

## Status

Documentation and repository skeleton (Release 1). The structure is defined in [ADR-008](docs/adr/0008-code-structure-clean-architecture.md); features start in Sprint 1.

## Planned stack

| Part | Technology | Decision |
| --- | --- | --- |
| Backend API | C# / ASP.NET Core, modular monolith | [ADR-001](docs/adr/0001-backend-aspnet-core-modular-monolith.md) |
| Database | PostgreSQL (Azure Flexible Server) | [ADR-002](docs/adr/0002-postgresql-primary-database.md) |
| Mobile apps | React Native with Expo: a client app and a caregiver app with shared packages | [ADR-003](docs/adr/0003-two-react-native-apps-shared-packages.md) |
| Client portal and admin panel | React + TypeScript (Vite) | [ADR-006](docs/adr/0006-web-apps-nextjs-site-react-portal-admin.md) |
| Public site | Next.js (existing vitalcarecr.com) | [ADR-006](docs/adr/0006-web-apps-nextjs-site-react-portal-admin.md) |
| Hosting | Azure | [ADR-007](docs/adr/0007-azure-cloud-provider.md) |

## Repository layout

| Folder | Content |
| --- | --- |
| `backend/` | ASP.NET Core modular monolith (`src/`, `tests/`), one Clean Architecture module per business area |
| `web/` | pnpm workspace: `apps/portal`, `apps/admin`, `packages/ui`, `packages/api-client`, `packages/config` |
| `mobile/` | React Native apps and shared packages (created when mobile work starts) |
| `infra/` | Local services (Docker Compose) and, later, Azure Bicep templates |
| `docs/`, `backlog/`, `scripts/` | Documentation, backlog seed and tooling |

The public site (vitalcarecr.com) lives in its own repository, [jeinando/vitalcare](https://github.com/jeinando/vitalcare).

## Getting started

Requirements: .NET SDK 10, Node.js 22 with pnpm 10, Docker (for PostgreSQL), Expo tooling (only for mobile work).

```bash
# Backend
docker compose -f infra/local/docker-compose.yml up -d   # first start creates the database roles (ADR-009)
dotnet build backend/VitalCare.slnx
dotnet test backend/VitalCare.slnx                       # integration tests need Docker (Testcontainers)

# Local database: connection string for the API, then migrations as vitalcare_migrator
dotnet user-secrets set ConnectionStrings:VitalCare \
  "Host=localhost;Database=vitalcare;Username=vitalcare_app;Password=vitalcare_app_local_only" \
  --project backend/src/VitalCare.Api
cd backend && dotnet tool restore
for project in src/Modules/{Providers,Catalog,Identity}/*.Infrastructure src/Shared/VitalCare.Shared.Infrastructure; do
  dotnet ef database update --project "$project" --startup-project "$project" \
    --connection "Host=localhost;Database=vitalcare;Username=vitalcare_migrator;Password=vitalcare_migrator_local_only"
done
cd .. && dotnet run --project backend/src/VitalCare.Api

# Web
cd web
pnpm install
pnpm dev:portal   # or pnpm dev:admin; the portal needs the API running
pnpm lint && pnpm typecheck && pnpm test && pnpm build
pnpm generate     # after an API change: build the backend first, then commit openapi.json and the types

# New backend module (creates the four projects and updates the solution)
python3 scripts/new_module.py Quoting
```

The roles script only runs on an empty data volume. If your local database existed before the roles were added, recreate it with `docker compose -f infra/local/docker-compose.yml down -v` (this deletes the local data).

Read [CONTRIBUTING.md](CONTRIBUTING.md) before opening a pull request.

## Documentation

| Document | Path |
| --- | --- |
| Architecture Decision Records | [docs/adr/](docs/adr/README.md) |
| C4 container view | [docs/architecture/c4-containers.md](docs/architecture/c4-containers.md) |
| Definition of Ready and Done | [docs/process/definition-of-ready-and-done.md](docs/process/definition-of-ready-and-done.md) |
| Release 1 backlog seed | [backlog/](backlog/README.md) |

## Way of working

- Work is tracked in GitHub Issues, one issue per user story or technical task, labeled by epic, priority and type.
- Every change goes through a pull request that follows the Definition of Done in the PR template.
- Personal and health data are handled under Costa Rica's Law 8968: encrypted, access-controlled and audited.
