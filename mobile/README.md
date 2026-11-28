# Mobile apps

Two Flutter apps share local packages (see [ADR-003](../docs/adr/0003-two-flutter-apps-shared-packages.md)):

| Path | Purpose |
| --- | --- |
| `apps/client` | "VitalCare" app for clients and patients |
| `apps/caregiver` | "VitalCare Cuidadores" app for caregivers |
| `packages/core` | API client, authentication, secure storage, push setup |
| `packages/ui` | Shared design system |

The projects are created when mobile work starts (caregiver app in Sprint 14, client app in Sprint 18) with:

```bash
flutter create --org com.vitalcarecr --project-name vitalcare_caregiver apps/caregiver
flutter create --org com.vitalcarecr --project-name vitalcare_client apps/client
flutter create --template=package packages/core
flutter create --template=package packages/ui
```

Each feature keeps three layers (`data`, `domain`, `presentation`) with the same dependency direction as the backend (ADR-008). State management and routing are chosen in a follow-up ADR before the first feature.
