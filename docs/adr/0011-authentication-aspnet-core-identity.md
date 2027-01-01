# ADR-011: Authentication with ASP.NET Core Identity

**Status**: Accepted · **Date**: 2027-01-01 · **Deciders**: Jacob Tellez (Technical Lead)

## Context

Clients, provider admins and caregivers need accounts before the platform can store any patient data. ADR-006 fixes how web sessions work (cookies set by the API) but not who stores the passwords. HU-001 asks for registration with a password of at least 12 characters, a verification email, and an answer that does not reveal whether an account exists.

ADR-009 also leaves a gap: every business table has a `provider_id`, but a person registers and signs in before any provider is known.

## Decision drivers

- Do not write our own password hashing, lockout or token code.
- Keep personal data in as few places as possible (Law 8968).
- No cost per user, and little to operate for one person.
- The same client can hire several providers when the marketplace grows.

## Considered options

| Question | Option | Pros | Cons |
| --- | --- | --- | --- |
| Accounts | **ASP.NET Core Identity** | Part of .NET; users stay in our PostgreSQL; includes hashing, lockout, tokens and two-step verification | We are responsible for account security |
| | External service (for example Microsoft Entra External ID) | Passwords and MFA are delegated | Personal data in another system; more setup; dependency on a vendor |
| Scope of an account | **One account for the whole platform** | One sign-in for every provider; matches how a person registers | Row-level security does not protect the account tables |
| | One account per provider | Same isolation as business tables | The same person needs several accounts; the provider must be known before signing in |

## Decision

### Accounts

- The Identity module uses **ASP.NET Core Identity** with its EF Core stores, in the `identity` schema. Only the module's Infrastructure project knows it; other modules use `Identity.Contracts`.
- An account belongs to a person, not to a provider. The account tables have no `provider_id` and are an exception to ADR-009, listed in `BusinessTableTests`. They hold only what signing in needs: never patient, health or payment data.
- What an account may do for a provider is stored apart, in a table with `provider_id`, when the first provider role is built.

### Passwords

- At least 12 characters and at most 128. No rules about symbols or capital letters. Common passwords are rejected with a list shipped with the API, so no password leaves the platform.
- Identity's hasher (PBKDF2 with HMAC-SHA512), with 210,000 iterations.

### Registration and verification

- Registration gives the same answer whether or not the email has an account. A new email receives a verification link; a registered one receives a notice that the account already exists. Both paths do the same password hashing, so the response time does not reveal the difference.
- The verification link opens the portal and carries its token in the URL fragment, which browsers do not send to servers, so it does not reach any log. It expires after 24 hours.
- Opening the link also asks for the password chosen at registration. Otherwise a stranger could register someone else's email, and its owner would activate an account with the stranger's password by opening the link.
- Registering an email that was never verified replaces its password and cancels the earlier links.
- An account cannot sign in until its email is verified.
- Registration, sign-in and recovery are rate limited by IP address.

### Email

- Azure Communication Services (ADR-007), called with the API's managed identity. Staging uses the domain Azure provides; production uses vitalcarecr.com, which needs DNS records.

### Left to other issues

- Session lifetime, lockout, CORS with credentials and anti-forgery: HU-002, following ADR-006.
- Two-step verification: HU-007, and required before the admin panel holds real data.
- How the mobile apps sign in: with the first mobile issue.

## Consequences

- Positive: no password or session code of our own, and no cost per user.
- Positive: a person keeps one account when more providers join.
- Negative: a leak of the account tables would be ours to handle.
- Negative: row-level security does not cover accounts. Every query on them must be limited to the signed-in user, and tests must check it.
- Negative: Identity's model is tied to EF Core, so it lives in Infrastructure and the module's Domain stays small.
