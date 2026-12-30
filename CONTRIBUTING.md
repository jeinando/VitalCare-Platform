# Contributing to VitalCare Platform

These rules apply to everyone who writes code or documentation for the platform, including the Technical Lead. The architecture is described in [docs/adr](docs/adr/README.md); read ADR-001 and ADR-008 first.

## Workflow

1. Pick an issue from the backlog. It must meet the [Definition of Ready](docs/process/definition-of-ready-and-done.md).
2. Create a branch from `main`: `<type>/<issue-number>-<short-description>`, for example `feat/12-quote-form`.
3. Commit small, working steps using Conventional Commits.
4. Open a pull request that references the issue (`Closes #12`) and complete the checklist in the template. It mirrors the Definition of Done.
5. `main` is protected: changes only arrive through a pull request with passing CI. Squash merge.

## Conventional Commits

Format: `<type>(<scope>): <summary in imperative mood>`

| Type | Use for |
| --- | --- |
| `feat` | A new user-facing capability |
| `fix` | A bug fix |
| `docs` | Documentation only |
| `refactor` | Code change that neither fixes a bug nor adds a feature |
| `test` | Adding or fixing tests |
| `chore` | Tooling, dependencies, configuration |
| `ci` | Pipeline changes |
| `perf` | Performance improvement |

Scopes are module or platform names: `quoting`, `payments`, `portal`, `admin`, `client-app`, `caregiver-app`, `infra`, `adr`.
Breaking changes add `!` after the scope and a `BREAKING CHANGE:` line in the body.

## Language

- Code, identifiers, comments, commit messages and technical documentation in `docs/` are written in English.
- Text shown to users is Spanish and lives in localization resources, never hardcoded in components or handlers.
- The backlog is written in Spanish.

## Clean Code rules

- **Names reveal intent.** `CalculateHolidaySurcharge`, not `Calc2`. No abbreviations except well-known ones (`Id`, `Url`).
- **Small functions that do one thing.** If a method needs a comment to explain a block, extract the block.
- **No magic numbers or strings.** Prices, levels and holidays come from versioned tables (ADR-004), never from literals.
- **No dead code.** Delete it; Git remembers. No commented-out code.
- **Comments explain why, not what.**
- **Prefer immutability.** Value objects and DTOs are immutable.
- **Fail clearly.** Validate at the boundary, return `Result<T>` for expected failures, throw only for unexpected ones, never swallow exceptions.
- **One level of abstraction per function.**
- **Leave the code cleaner than you found it**, in the same pull request only when the change is small and related.

## Architecture rules (backend)

- Follow the dependency rules in ADR-008. The architecture tests fail the build when they are broken.
- Modules talk to each other only through `Contracts`.
- Business rules go in Domain. Handlers in Application orchestrate; they do not contain rules that belong to an entity.
- No `DbContext` or EF Core types outside Infrastructure.
- HTTP endpoints are thin controllers in the module's Infrastructure project (`Controllers/`): receive the request, call one handler, translate the `Result<T>`. No business rules and no database access. The pattern is in ADR-008.
- Requests and responses are records. Never receive or return a Domain entity.
- Errors become `ProblemDetails` only through `ToProblem()`, which sends the error code and never the description.
- Every action declares `[Authorize(Policy = ...)]` or `[AllowAnonymous]` explicitly. Endpoints that read or change patient data or payments write to the audit log.

## Security and privacy rules

- Never commit secrets, keys, connection strings or real personal data. Use Key Vault and local user secrets. Test data is synthetic.
- Health fields are encrypted before they are stored (TEC-06). Do not log them.
- Do not put personal data in URLs, logs or error messages.
- Add or update the threat notes in the pull request when you change authentication, authorization, payments or file uploads.
- Dependencies: prefer actively maintained libraries with permissive licenses. Check the license before adding one.

## Testing

- New behavior comes with tests. A bug fix starts with a failing test.
- Backend: xUnit, Shouldly, NSubstitute; integration tests use a real PostgreSQL through Testcontainers.
- Web: Vitest for logic and components, Playwright for critical flows.
- Mobile: Jest with React Native Testing Library, including tests for the care-log offline flow.
- Tests are deterministic: no real clock, no network, no shared state.

## Code style and tooling

- Backend: `.editorconfig`, nullable reference types and warnings as errors. Run `dotnet format`.
- Web: TypeScript `strict`, ESLint and Prettier from `web/packages/config`. Run `pnpm lint` and `pnpm typecheck`.
- Mobile: TypeScript `strict`, ESLint and Prettier, same rules as the web.
- CI runs all of the above on every pull request.

## Documentation

- A decision that affects architecture, security or data goes into a new ADR in the same pull request.
- Changes to public API behavior update the OpenAPI contract; the web and mobile clients are generated from it.
- Update the backlog item when scope changes.
