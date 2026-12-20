# Mobile apps

Two React Native apps (Expo, TypeScript) share local packages (see [ADR-003](../docs/adr/0003-two-react-native-apps-shared-packages.md)):

| Path | Purpose |
| --- | --- |
| `apps/client` | "VitalCare" app for clients and patients |
| `apps/caregiver` | "VitalCare Cuidadores" app for caregivers |
| `packages/core` | API client, authentication, secure storage, push setup |
| `packages/ui` | Shared design system |

The projects are created when mobile work starts (caregiver app in Sprint 14, client app in Sprint 18). Requirements: Node.js 22 and pnpm 10, plus Android Studio and Xcode for local device builds. Start each app with:

```bash
pnpm create expo-app apps/caregiver --template default
pnpm create expo-app apps/client --template default
```

Each feature keeps three layers (`data`, `domain`, `presentation`) with the same dependency direction as the backend (ADR-008). State management and routing are chosen in a follow-up ADR before the first feature. Whether the mobile workspace joins the web one is checked during setup, because Metro and pnpm need extra configuration.
