# Architecture Decision Records

Each ADR follows the [MADR](https://adr.github.io/madr/) format and records a decision currently in force. The history of how each decision changed lives in the Git history and pull requests of this folder.

| ADR | Title | Status |
| --- | --- | --- |
| [ADR-001](0001-backend-aspnet-core-modular-monolith.md) | Backend on C# / ASP.NET Core as a modular monolith | Accepted |
| [ADR-002](0002-postgresql-primary-database.md) | PostgreSQL as the primary database | Accepted |
| [ADR-003](0003-two-react-native-apps-shared-packages.md) | Two React Native apps (client and caregiver) with shared packages | Accepted |
| [ADR-004](0004-rules-based-quoting-engine.md) | Rules-based quoting engine, no AI in the MVP | Accepted |
| [ADR-005](0005-manual-payments-sinpe-transfer.md) | Manual payments via SINPE Móvil and bank transfer | Accepted |
| [ADR-006](0006-web-apps-nextjs-site-react-portal-admin.md) | Public site on Next.js; client portal and admin panel as React + TypeScript SPAs | Accepted |
| [ADR-007](0007-azure-cloud-provider.md) | Azure as the cloud provider | Accepted |
| [ADR-008](0008-code-structure-clean-architecture.md) | Code structure with Clean Architecture and Clean Code | Accepted |
| [ADR-009](0009-provider-isolation-row-level-security.md) | Provider isolation with row-level security and database roles | Accepted |
| [ADR-010](0010-audit-log.md) | Audit log for patient and payment data | Accepted |
| [ADR-011](0011-authentication-aspnet-core-identity.md) | Authentication with ASP.NET Core Identity | Accepted |

## Follow-up ADRs (during project setup)

- Mobile state management and routing.
- Notification service.

## Changing a decision

Open a pull request that edits the ADR so it states the new decision, and explain the reason for the change in the pull request description. For a new decision, copy the structure of an existing ADR and number it sequentially (`0011-short-title.md`).
