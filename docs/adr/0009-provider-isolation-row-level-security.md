# ADR-009: Provider isolation with row-level security and database roles

**Status**: Accepted · **Date**: 2026-12-17 · **Deciders**: Jacob Tellez (Technical Lead)

## Context

ADR-002 requires a `provider_id` on every business table, isolation in the application, and PostgreSQL row-level security (RLS) as defense in depth. It does not say how the current provider reaches the database, which roles connect, or how migrations run. TEC-04 needs those answers before any module stores business data.

## Decision drivers

- One provider must never read or change another provider's data, even if a query in the application forgets its filter.
- Pooled connections must never carry one request's provider into another request.
- If the provider is unknown, the system must show nothing rather than everything (fail closed).
- The application must not be able to change the schema or switch RLS off.

## Considered options

| Question | Option | Pros | Cons |
| --- | --- | --- | --- |
| Passing the provider | **Transaction-local setting (`SET LOCAL`)** | Ends with the transaction; nothing to reset on pooled connections | Must be sent with every transaction or statement |
| | Session-level setting, reset when the connection returns to the pool | One statement per connection | One missed reset leaks data between providers |
| Roles | Two roles (owner that logs in, app) | Fewer roles and passwords | Several migration identities would end up owning objects |
| | **Three roles (owner without login, migrator, app)** | Ownership is stable; migration logins can change without moving ownership; logs show who migrated | One more role |

## Decision

### Provider in the database

- The policy on every business table compares `provider_id` with `NULLIF(current_setting('app.provider_id', true), '')::uuid`. When the setting is missing, no row matches, for both reading (`USING`) and writing (`WITH CHECK`).
- Tables use `ENABLE` and `FORCE ROW LEVEL SECURITY`, so the policy also applies to the owner.
- `TenantCommandInterceptor` (Shared.Infrastructure) sets `SET LOCAL app.provider_id`:
  - in a transaction, once when the transaction starts. `ModuleDbContext` makes every `SaveChanges` run in a transaction;
  - outside a transaction (queries, bulk updates), in the same batch as the command.
- Every migration that creates a business table calls `migrationBuilder.EnableProviderIsolation(schema, table)`. An integration test fails if a table lacks `provider_id`, the policy or forced RLS. The provider registry (`providers.providers`) and the migration history tables are the only exceptions.
- `ITenantContext` (Shared.Kernel) gives the current provider. Until authentication exists, `NoTenantContext` returns none, so business data stays hidden.

### Provider in the application

- `ModuleDbContext` adds a query filter on `ProviderId` to every business entity. The filter reads the provider on each query, not when the model is built.

### Roles

| Role | Login | Purpose |
| --- | --- | --- |
| `vitalcare_owner` | No | Owns schemas and tables |
| `vitalcare_migrator` | Yes | Runs migrations; member of `vitalcare_owner`, acts as it by default |
| `vitalcare_app` | Yes | The API: reads and writes data through default privileges; owns nothing; `NOBYPASSRLS` |

- A read-only role is not created until a concrete consumer needs one. Its decision must cover whether it bypasses RLS and how its reads are audited.
- Local, CI and test databases create the roles with `infra/local/initdb/01-roles.sql`. Real environments define them with their own credentials in Key Vault (TEC-03).

### Schema and migrations

- Each module has its own schema and migration history table (`<schema>.__ef_migrations_history`).
- Table and column names are snake_case, set by `ModuleDbContext` without an extra package.
- The pipeline builds one EF Core migration bundle per module and applies it as `vitalcare_migrator`.

## Consequences

- Positive: a forgotten filter in a query, or a bug in the application filter, does not expose another provider's data.
- Positive: a request without a provider sees no business data instead of all of it.
- Negative: code that uses an external transaction (`Database.UseTransaction`) does not get the provider set and sees no rows. Use `BeginTransaction` on the context instead.
- Negative: platform-wide operations (administration, reports across providers) will need an explicit, audited path. Decide it in a new ADR when the first one is built.
