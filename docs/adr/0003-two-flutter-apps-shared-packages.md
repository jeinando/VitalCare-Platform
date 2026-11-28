# ADR-003: Two Flutter apps (client and caregiver) with shared packages

**Status**: Accepted · **Date**: 2026-11-28 · **Deciders**: Jacob Tellez

## Context

Clients (and patients with their own account) and caregivers both need a mobile app on Android and iOS. The two audiences have very different jobs: clients quote, book, pay and follow the care log; caregivers see their schedule, check in and out, and write the care log. The platform is also meant to grow into a marketplace where freelance caregivers and other companies offer services. One developer builds and maintains everything, with automated tests and full control of the source code.

## Decision drivers

- A clear, focused experience for each audience.
- Room to grow into a multi-provider marketplace without a later migration.
- Stricter controls for caregivers, who see patient health data.
- Clear store listings and app review for each audience, and independent releases.
- Full source control, automated testing and CI.
- Minimal duplicated code for a one-person team.

## Considered options

| Option | Pros | Cons |
| --- | --- | --- |
| Two Flutter apps in one repository, with shared packages | Focused apps, independent releases, clear store listings; shared code stays in one place | Two store listings and two build pipelines |
| One Flutter app with roles | One listing and one pipeline | Mixed navigation; harder to grow into a marketplace; one release for both audiences |
| React Native | Large ecosystem | Less team experience with it |
| FlutterFlow | Very fast prototyping | Limited testing, code ownership and review workflow |

## Decision

Build **two Flutter apps** in the main repository, sharing code through local Dart packages:

| Part | Purpose |
| --- | --- |
| `mobile/apps/client` | "VitalCare" app for clients and patients: quotes, bookings, payments, care log, notifications |
| `mobile/apps/caregiver` | "VitalCare Cuidadores" app: assignments, minimum patient data, check-in and out, care log |
| `mobile/packages/core` | API client generated from the backend OpenAPI contract, authentication, secure token storage, push notification setup |
| `mobile/packages/ui` | Shared design system and components |

Guidelines:

- Feature-first folders inside each app (`features/booking`, `features/care_log`, ...).
- Tokens stored in secure storage (Keychain / Keystore), never in plain preferences.
- Push notifications through Firebase Cloud Messaging for Android and iOS.
- Caregiver care-log entries are saved locally first and synced when the connection returns.
- Each app only accepts accounts of its own role, and the API authorizes every request.
- State management and routing are chosen during project setup and recorded as a follow-up ADR.

## Consequences

- Positive: each app is smaller and focused; the caregiver app can have stricter session rules and can be distributed privately if needed.
- Positive: the structure matches the future marketplace (customer app and provider app).
- Negative: two store listings, two signing setups and two build pipelines to maintain.
- Negative: shared packages need discipline: anything used by both apps lives in `core` or `ui`, never copied.
