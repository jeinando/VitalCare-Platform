# VitalCare Platform

Web and mobile platform to quote, book, pay for and follow home care services in Costa Rica. It handles health data (Ley 8968), so security and auditability come before speed.

## Read first

- `docs/adr/` holds the decisions in force. Read ADR-001 (backend) and ADR-008 (code structure) before changing code. Do not contradict an ADR; if a decision must change, edit or add an ADR in the same pull request.
- `CONTRIBUTING.md` has the workflow, Clean Code, security and testing rules.
- `backlog/backlog.json` and the GitHub issues describe what to build. Reference the issue in the branch name and PR (`Closes #N`).

## Layout

- `backend/`: ASP.NET Core modular monolith (.NET 10). `src/Modules/<Module>/` has four projects: Domain, Application, Infrastructure, Contracts. `src/Shared/` has the kernel and shared infrastructure. `src/VitalCare.Api` is the host.
- `web/`: pnpm workspace with `apps/portal` and `apps/admin` (React + TypeScript, Vite), plus `packages/ui`, `api-client`, `config`.
- `mobile/`: two React Native apps (Expo, TypeScript) and shared packages (created when mobile work starts).
- `infra/`: local Docker Compose and, later, Bicep. The public site lives in another repository and is not part of this one.

## Hard rules

- Dependency direction: Domain depends only on the kernel; Application on Domain and Contracts; Infrastructure on Application and Domain; Contracts on nothing. A module uses another module only through its Contracts. `backend/tests/VitalCare.ArchitectureTests` enforces this; never weaken those tests to make a change pass.
- Use cases are folders with a command or query, a handler and a validator. Handlers implement `ICommandHandler` / `IQueryHandler` from the kernel. Do not add MediatR or AutoMapper (commercial licenses). Expected failures return `Result<T>`; exceptions are only for unexpected conditions.
- Create new modules with `python3 scripts/new_module.py <Name>`, then reference its Infrastructure project from `VitalCare.Api` call its `Add<Name>Module` in `Program.cs` and add its assembly to `AddControllers()` with `AddApplicationPart`.
- Code, identifiers, comments, commit messages and technical docs are in English. User-facing text is Spanish and lives in localization resources. The backlog is in Spanish.
- No secrets or real personal data in the repo. Health fields are encrypted and never logged. Every endpoint declares its authorization policy.
- HTTP endpoints are thin controllers in the module's Infrastructure project, folder `Controllers/`, created with the first real endpoint (pattern in ADR-008). They call a handler, use request and response records (never Domain entities) and turn an `Error` into a response with `ToProblem()`. Every action declares `[Authorize(Policy = ...)]` or `[AllowAnonymous]`. Do not add Minimal API endpoints; `/health` is the only one.
- Do not add a dependency without checking its license and maintenance status.
- Do not push to `main`. Work on a branch (`<type>/<issue>-<description>`), use Conventional Commits and open a pull request.

## Commands

```bash
# Backend (from the repository root)
dotnet build backend/VitalCare.slnx
dotnet test backend/VitalCare.slnx
dotnet run --project backend/src/VitalCare.Api
docker compose -f infra/local/docker-compose.yml up -d   # PostgreSQL

# Web (from web/)
pnpm install
pnpm format:check && pnpm lint && pnpm typecheck && pnpm test && pnpm build
pnpm generate        # API types, after building a backend change to the API
pnpm dev:portal      # or pnpm dev:admin
```

Run the relevant build, tests and lint before saying a change is done. CI runs the same steps on every pull request.

## Working style

- Start from the backlog item's acceptance criteria. Write or update tests with the change; a bug fix starts with a failing test.
- Keep changes small and focused on one issue. Leave unrelated cleanup for its own pull request.
- Prefer the simplest code that meets the criteria. Names reveal intent, functions stay short, no dead code, no magic numbers (prices and holidays come from versioned tables, ADR-004).
- Ask before making a decision that affects architecture, security or data and is not covered by an ADR.
