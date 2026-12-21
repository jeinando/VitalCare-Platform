# ADR-010: Audit log for patient and payment data

**Status**: Accepted · **Date**: 2026-12-21 · **Deciders**: Jacob Tellez (Technical Lead)

## Context

ADR-002 requires an `audit_log` table that records who read or changed patient and payment data, and the Definition of Done requires every access to patient data to be written to it. TEC-05 asks that each entry records user, action, entity, date and origin, that the application cannot modify the log, and that the retention period is defined. Law 8968 requires that access to personal health data can be accounted for.

## Decision drivers

- A change to audited data must never be saved without its audit entry.
- The application role must not be able to rewrite or delete history.
- Auditing must not depend on each handler remembering to do it.
- Keep only the personal data the log needs, and only for as long as it is needed.

## Considered options

| Question | Option | Pros | Cons |
| --- | --- | --- | --- |
| Writing entries for changes | **Same transaction as the change** | No change is ever saved unaudited | Every module's DbContext maps the audit table |
| | Separate write after the change commits | Simpler | A crash between the two leaves a change unaudited |
| Finding changes | **EF Core interceptor on entities marked `IAudited`** | Automatic; cannot be forgotten | Only covers changes saved through EF Core |
| | Handler decorators | Explicit per use case | Each use case must opt in |
| Origin | **IP address and client app** | Enough to trace an incident | The IP address is personal data |
| | Client app only | No extra personal data | Little help in an incident |

## Decision

### What is recorded

- One row in `audit.audit_log` per read or change of an audited entity: `provider_id`, `user_id`, `action` (`Read`, `Create`, `Update`, `Delete`), `entity_type`, `entity_id`, `occurred_at`, `ip_address` and `client_app`.
- No field values are stored, so no health data reaches the log.
- `client_app` comes from the `X-Client-App` header. Only the known apps (`portal`, `admin`, `client-app`, `caregiver-app`) are stored; any other value is stored as `unknown`.
- Behind the Azure load balancer the IP address comes from forwarded headers, configured with the infrastructure (TEC-03).

### How it is written

- Domain entities with patient or payment data implement `IAudited` (Shared.Kernel).
- `AuditChangesInterceptor` adds an entry for every audited entity that is added, modified or deleted, in the same `SaveChanges` and therefore the same transaction. If the entry cannot be saved, the change rolls back.
- Reads are recorded by calling `IAuditLog.RecordReadAsync` before the data is returned. A failed insert fails the read.
- Without an authenticated user or a provider, the entry cannot be built and the read or change fails (fail closed).

### Storage and protection

- Shared.Infrastructure owns the `audit` schema and its migrations, like a module (ADR-008, ADR-009). Every module's DbContext maps the table without creating it.
- The table has `provider_id` and forced row-level security like every business table: a provider sees only its own entries.
- `vitalcare_app` can only insert and select: the migration revokes `UPDATE`, `DELETE` and `TRUNCATE`. Only the owner role, through a reviewed migration, can change the table.

### Retention

- Entries are kept for **5 years** from `occurred_at`, then deleted. The deletion job is built before the first entries reach that age.

## Consequences

- Positive: a change to patient or payment data cannot be committed without its audit entry.
- Positive: the API cannot hide what it did, even with a bug or a stolen app credential.
- Negative: changes made outside EF Core (raw SQL, `ExecuteUpdate`, `ExecuteDelete`) are not audited automatically. Code that uses them on audited tables must record entries itself; prefer loading the entities.
- Negative: reading a list records one entry per entity, which grows the table quickly. Revisit indexes and partitioning when the log query (HU-042) is built.
- Negative: platform-wide reading of the log across providers needs the audited path that ADR-009 leaves to a future ADR.
