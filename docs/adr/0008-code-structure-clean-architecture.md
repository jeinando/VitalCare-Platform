# ADR-008: Code structure with Clean Architecture and Clean Code

**Status**: Accepted · **Date**: 2026-11-28 · **Deciders**: Jacob Tellez (Technical Lead)

## Context

ADR-001 chooses a modular monolith on ASP.NET Core with Clean Architecture inside each module. ADR-003 and ADR-006 define the web and mobile applications. Before writing code we need one agreed repository layout and a set of rules that keep the code readable, testable and secure as the platform grows into a multi-provider marketplace. The public website lives in its own repository (`jeinando/vitalcare`) and is out of scope here.

## Decision drivers

- Business rules (quoting, payments, care log) must not depend on frameworks, databases or the web layer.
- Module boundaries must be enforceable by tools, not by good intentions.
- One part-time developer: few moving parts, no paid or restrictively licensed libraries in the core.
- Code that is easy to review, audit and test (ISO/IEC 25010 maintainability, OWASP ASVS).

## Considered options

| Option | Pros | Cons |
| --- | --- | --- |
| Single Clean Architecture solution (the common template layout) | Simple, well known | No module boundaries; every feature shares one Application project |
| **Modular monolith, 4 projects per module** | Boundaries enforced by project references; modules can be extracted later | More projects and more initial setup |
| One project per module with folders | Fewer projects | Boundaries enforced only by convention and tests |

## Decision

Use a **monorepo** (except the public site) with one folder per platform, and **Clean Architecture per backend module**.

### Repository layout

```text
backend/
  src/
    VitalCare.Api/                    host: composition root, middleware, OpenAPI
    Shared/
      VitalCare.Shared.Kernel/        base types (Entity, Result, Error, domain events) and use-case handler interfaces
      VitalCare.Shared.Infrastructure/  clock, audit log, field encryption, tenant context
    Modules/<Module>/
      VitalCare.Modules.<Module>.Domain/
      VitalCare.Modules.<Module>.Application/
      VitalCare.Modules.<Module>.Infrastructure/
      VitalCare.Modules.<Module>.Contracts/
  tests/
    VitalCare.ArchitectureTests/
    VitalCare.Modules.<Module>.UnitTests/         added with the first code of the module
    VitalCare.Modules.<Module>.IntegrationTests/  added with the module's persistence
    VitalCare.Shared.Kernel.UnitTests/
web/                                  pnpm workspace
  apps/portal/                        client portal (React + TypeScript, Vite)
  apps/admin/                         admin panel (React + TypeScript, Vite)
  packages/ui/                        shared components and design tokens
  packages/api-client/                client generated from the OpenAPI contract
  packages/config/                    shared ESLint, TypeScript and Prettier configuration
mobile/                               React Native apps and packages (see ADR-003)
infra/                                Bicep templates (ADR-007)
docs/  backlog/  scripts/  .github/
```

Modules: Identity, Providers, Patients, Catalog, Quoting, Bookings, CareLog, Payments, Notifications, Admin (see ADR-001). Providers holds the provider (tenant) registry of ADR-009.

### Dependency rules (backend)

| Project | May reference | Contains |
| --- | --- | --- |
| Domain | Shared.Kernel | Entities, value objects, domain services, domain events, repository interfaces |
| Application | Domain, own Contracts, other modules' Contracts | Use cases (command and query handlers), validators, ports for external services |
| Infrastructure | Application, Domain, Shared.Infrastructure | EF Core mapping and migrations, repositories, external adapters, HTTP controllers, module registration |
| Contracts | nothing | Public DTOs, integration events and the module facade interface |

- A module never references another module's Domain, Application or Infrastructure. It only references its Contracts.
- `VitalCare.Api` references each module's Infrastructure only to register it and its controllers.
- Each module owns its own PostgreSQL schema and its own `DbContext`. Tables of one module are never queried from another.
- Every business table carries `provider_id` (ADR-002).
- `VitalCare.ArchitectureTests` (NetArchTest) fails the build if any rule above is broken. It also checks that controllers live in Infrastructure, do not use a `DbContext` and declare authorization on every action.

### Use cases

- One folder per use case inside Application, for example `Quotes/CreateQuote/` with `CreateQuoteCommand`, `CreateQuoteHandler` and `CreateQuoteValidator`.
- Handlers implement small own interfaces (`ICommandHandler<TCommand, TResult>`, `IQueryHandler<TQuery, TResult>`). Cross-cutting behavior (validation, logging, transactions, audit) is added with decorators.
- No MediatR or AutoMapper: both moved to a commercial license in 2025 and the core should not depend on a licensed library. Mapping is explicit, or generated at compile time.
- Expected failures (validation, not found, rule violated) return `Result<T>` with an `Error`. Exceptions are only for unexpected conditions.

### HTTP layer

Endpoints are **ASP.NET Core controllers**, not Minimal APIs. Both can keep the HTTP layer thin; controllers are the style the developer already knows, and one person maintains the platform. `/health` stays as a Minimal API endpoint in the host.

- Controllers live in the module's Infrastructure project, in `Controllers/`. The folder is created with the module's first real endpoint. `VitalCare.Api` registers them with `AddControllers()` and one `AddApplicationPart()` per module.
- A controller receives the request, calls one handler and translates the `Result<T>`. It has no business rules and does not use a `DbContext`.
- Requests and responses are records next to the controller. Domain entities never cross the HTTP boundary.
- Every action declares `[Authorize(Policy = ...)]` or `[AllowAnonymous]` itself, so its access is visible where it is defined.
- `ToProblem()` (Shared.Infrastructure) is the only translation from `Error` to `ProblemDetails`. It sends the error code and never the description, which could contain personal data. Requests that fail model binding use the same format and do not repeat the submitted values.

| `ErrorType` | HTTP status |
| --- | --- |
| `Validation` | 400 |
| `Unauthorized` | 401 |
| `Forbidden` | 403 |
| `NotFound` | 404 |
| `Conflict` | 409 |
| `Failure` (a business rule was not met) | 422 |

Example, with illustrative names:

```csharp
[ApiController]
[Route("catalog/services")]
public sealed class ServicesController(
    IQueryHandler<GetServiceQuery, ServiceDetails> getService) : ControllerBase
{
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<ServiceResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var result = await getService.HandleAsync(new GetServiceQuery(id), cancellationToken);
        return result.IsSuccess ? Ok(ServiceResponse.From(result.Value)) : result.Error.ToProblem();
    }
}

public sealed record ServiceResponse(Guid Id, string Name, string Description)
{
    public static ServiceResponse From(ServiceDetails service) =>
        new(service.Id, service.Name, service.Description);
}
```

### Clean Code rules

- Code, identifiers, comments and commit messages are in English; user-facing text is in Spanish and lives in localization resources.
- Names reveal intent; functions do one thing and stay short; no commented-out code; no magic numbers (pricing, holidays and levels come from versioned tables).
- Nullable reference types and warnings-as-errors on; TypeScript `strict` on in web and mobile.
- No secrets in code or configuration files; they live in Key Vault and local user secrets.
- Details are in [CONTRIBUTING.md](../../CONTRIBUTING.md).

### Web and mobile

- Feature-first folders in each app (`features/booking`, `features/care-log`, ...). Shared code goes into `packages/`, never copied between apps.
- Mobile features keep three layers (`data`, `domain`, `presentation`) with the same dependency direction as the backend.
- The portal and the admin panel only talk to the API through `packages/api-client`.

### Tests

- Domain and Application: unit tests (xUnit, Shouldly, NSubstitute).
- Infrastructure: integration tests against a real PostgreSQL (Testcontainers).
- Architecture tests run in CI on every pull request. Web: Vitest and Playwright. Mobile: Jest and React Native Testing Library.

## Consequences

- Positive: business rules are testable without a database or a web server; boundaries are enforced by the compiler and by tests.
- Positive: a module can later become its own service by keeping its Contracts and replacing in-process calls with HTTP or messages.
- Negative: four projects per module add setup work. The script `scripts/new_module.py` creates them and updates the solution.
- Negative: no mediator library means a little own infrastructure code to maintain.
- Negative: controllers need more ceremony than Minimal APIs (a class, attributes and explicit registration per module).
- Follow-up: the public site shares nothing with the monorepo. If it needs the design tokens, they are published as a package from `web/packages/ui`.
