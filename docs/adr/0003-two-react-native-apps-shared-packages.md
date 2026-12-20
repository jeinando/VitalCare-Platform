# ADR-003: Two React Native apps (client and caregiver) with shared packages

**Status**: Accepted · **Date**: 2026-11-28 · **Amended**: 2026-12-20 (React Native with Expo replaces Flutter) · **Deciders**: Jacob Tellez

## Context

Clients (and patients with their own account) and caregivers both need a mobile app on Android and iOS. The two audiences have very different jobs: clients quote, book, pay and follow the care log; caregivers see their schedule, check in and out, and write the care log. The platform is also meant to grow into a marketplace where freelance caregivers and other companies offer services. One developer builds and maintains everything, with automated tests and full control of the source code.

The web apps already use React and TypeScript (ADR-006), so the same language, tooling and API types can serve the mobile apps.

## Decision drivers

- A clear, focused experience for each audience.
- Room to grow into a multi-provider marketplace without a later migration.
- Stricter controls for caregivers, who see patient health data.
- Clear store listings and app review for each audience, and independent releases.
- Full source control, automated testing and CI.
- Minimal duplicated code and one language across the front ends for a one-person team.

## Considered options

| Option | Pros | Cons |
| --- | --- | --- |
| Two React Native apps (Expo, TypeScript) in one repository, with shared packages | One language and toolchain with the web; API types and validation shared with the portal; focused apps, independent releases; Expo simplifies builds, push notifications and updates | Native components differ between Android and iOS, so more device testing; offline sync needs care; two store listings and two build pipelines |
| Two Flutter apps with shared Dart packages | Identical look on every device; strong tooling | A second language and toolchain (Dart) for one developer; no code or types shared with the web |
| One React Native app with roles | One listing and one pipeline | Mixed navigation; harder to grow into a marketplace; one release for both audiences |
| FlutterFlow | Very fast prototyping | Limited testing, code ownership and review workflow |

## Decision

Build **two React Native apps** with **Expo** and **TypeScript** (`strict`) in the main repository, sharing code through local packages:

| Part | Purpose |
| --- | --- |
| `mobile/apps/client` | "VitalCare" app for clients and patients: quotes, bookings, payments, care log, notifications |
| `mobile/apps/caregiver` | "VitalCare Cuidadores" app: assignments, minimum patient data, check-in and out, care log |
| `mobile/packages/core` | API client generated from the backend OpenAPI contract, authentication, secure token storage, push notification setup |
| `mobile/packages/ui` | Shared design system and components |

Guidelines:

- Feature-first folders inside each app (`features/booking`, `features/care-log`, ...).
- Tokens stored in secure storage (`expo-secure-store`, backed by Keychain and Keystore), never in plain preferences.
- Push notifications through Firebase Cloud Messaging for Android and iOS, using the native device token from `expo-notifications`.
- Caregiver care-log entries are saved locally first (`expo-sqlite`, outbox table) and synced when the connection returns.
- Each app only accepts accounts of its own role, and the API authorizes every request.
- The OpenAPI contract is the single source for API types in web and mobile; the mobile workspace is separate from the web one until a setup check shows they can be joined without trouble.
- State management and routing are chosen during project setup and recorded as a follow-up ADR.

## Consequences

- Positive: each app is smaller and focused; the caregiver app can have stricter session rules and can be distributed privately if needed.
- Positive: the structure matches the future marketplace (customer app and provider app).
- Positive: one language and one set of lint, format and test tools across web and mobile.
- Negative: two store listings, two signing setups and two build pipelines to maintain.
- Negative: shared packages need discipline: anything used by both apps lives in `core` or `ui`, never copied.
- Negative: the offline care-log flow is the riskiest part; it is tested early on real devices.
