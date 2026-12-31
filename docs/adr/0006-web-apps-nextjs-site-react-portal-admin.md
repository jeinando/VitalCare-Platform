# ADR-006: Public site on Next.js; client portal and admin panel as React + TypeScript SPAs

**Status**: Accepted · **Date**: 2026-11-26 · **Deciders**: Jacob Tellez

## Context

vitalcarecr.com already exists as a public Next.js site that only shows the services; it handles no client data. The platform also needs a logged-in web portal for clients and a back office for provider admins. Both handle health and payment data, and both sit behind a login, so they need no SEO or server-side rendering. Health and payment data are protected by the backend API (ADR-001, ADR-002), which authorizes, encrypts and audits every request.

## Decision drivers

- Keep health data out of the marketing site's attack surface.
- Long-term maintainability and access to developers.
- A large ecosystem for data-heavy screens: calendars, tables, forms, charts.
- Type safety for a domain with money, schedules and health data.
- Simple, low-cost hosting with no extra server to patch.
- Independent deployments: a marketing change must never redeploy the portal.

## Considered options

| Option | Pros | Cons |
| --- | --- | --- |
| React + TypeScript SPAs built with Vite | Simple to learn and maintain; static hosting; same React components as the public site; types generated from the API | No server layer: cookies, CORS and CSRF must be configured exactly |
| Next.js + TypeScript | Server layer can hold tokens; same framework as the public site | SEO and SSR are not needed here; more concepts; needs a Node server |
| React + JavaScript | Fastest start | No type checking for money, schedules and health data |
| Blazor | Shares C# models with the backend | Smaller ecosystem and talent pool; heavy WebAssembly download or a permanent server connection |

## Decision

Split the web presence by subdomain. The client portal and the admin panel are **two separate single-page applications with React and TypeScript, built with Vite**:

| Subdomain | App | Technology | Hosting | Data |
| --- | --- | --- | --- | --- |
| vitalcarecr.com | Public site | Next.js (existing) | Vercel | No patient data |
| app.vitalcarecr.com | Client portal | React + TypeScript (Vite) | Azure Static Web Apps | Clients and patients, through the API |
| admin.vitalcarecr.com | Provider and platform admin panel | React + TypeScript (Vite) | Azure Static Web Apps | Admin roles only, mandatory MFA |
| api.vitalcarecr.com | Backend API (ADR-001) | ASP.NET Core | Azure App Service | The only component that talks to the database |

The public site links to the portal ("Cotizar" / "Iniciar sesión") and to the app stores. A WhatsApp chatbot is not part of the MVP; if one is added later, it must go through the API like any other client.

Rules:

- TypeScript in `strict` mode; no plain JavaScript files in the apps.
- The TypeScript API client is generated from the backend OpenAPI contract in CI; no hand-written request types. Building the API writes `openapi.json`, and `pnpm generate` writes the types with `swagger-typescript-api`; both are committed, and CI fails if they are out of date.
- The API keeps the session in `HttpOnly`, `Secure`, `SameSite=Strict` cookies; tokens are never stored in `localStorage` or readable by JavaScript.
- The API accepts requests only from the portal and admin origins (CORS with credentials) and requires an anti-forgery token on every state-changing request (CSRF protection).
- The admin panel uses its own session with a shorter lifetime and mandatory MFA.
- A shared UI package (design system) is used by the public site, the portal and the admin panel.
- Strict security headers, including a Content Security Policy, set in the Static Web Apps configuration.
- The API remains the only authority for authorization; hiding a screen in the UI is never a security control.

## Consequences

- Positive: a breach or bug in the marketing site cannot reach patient data; sessions are scoped per subdomain.
- Positive: simple apps, cheap static hosting and no front-end server to patch; health data only travels between the browser and the API.
- Positive: one component library (React) across the public site, portal and admin panel.
- Negative: with no server layer, the cookie, CORS and CSRF setup must be exact and covered by tests.
- Negative: generated API types must be regenerated on every API contract change; CI fails if they are out of date.
