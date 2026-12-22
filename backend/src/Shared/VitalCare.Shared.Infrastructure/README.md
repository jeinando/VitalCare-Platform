Cross-cutting infrastructure shared by all modules: clock, audit log, field encryption and tenant (provider) context.
Each piece is added by its own backlog item (TEC-04, TEC-05, TEC-06).

- `Persistence/`: module DbContext base, provider isolation (TEC-04, ADR-009).
- `Auditing/`: audit log of patient and payment data and its migrations in `Persistence/Migrations` (TEC-05, ADR-010).
