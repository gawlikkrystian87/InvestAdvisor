# IAA-68: Owner Authentication

## Status
IMPLEMENTED

## Context/problem

IAA-68 requires a private, owner-only authentication and session system for the
single-owner InvestAdvisor instance. The first-owner bootstrap must prevent an
unauthorized browser or process from claiming the instance.

## Intended outcome

Provide passkey-based owner authentication, a server-only first-owner bootstrap
code, PostgreSQL-backed owner and passkey persistence, secure sessions, CSRF
protection, and account-level login attempt limits.

## Scope

- Add an owner account model and passkey credential persistence.
- Add first-owner bootstrap using a server environment variable.
- Add passkey registration and authentication using WebAuthn.
- Close registration after the owner account exists.
- Add secure, HTTP-only, SameSite cookies for authenticated sessions.
- Validate Origin and anti-forgery tokens on mutating HTTP requests.
- Add account-level failed-attempt tracking and temporary lockout.
- Add focused server tests for bootstrap, passkey, session, CSRF, and lockout behavior.
- Document environment configuration and local bootstrap steps.

## Non-goals

- Password authentication.
- Multiple owner accounts or invitations.
- Account recovery beyond reissuing a passkey through an authenticated owner flow.
- External identity providers.
- OAuth/OIDC federation.
- Encryption at rest for database credentials or passkey public keys.
- Secret rotation automation.

## Agreed behavior and approach

- Use passkeys (WebAuthn) as the primary login mechanism.
- Supply the first-owner bootstrap code through the
  `InvestAdvisor__Auth__BootstrapCode` environment variable.
- Store owner identity, passkey credentials, and authentication state in
  PostgreSQL.
- Use ASP.NET Core cookie authentication for server-side sessions.
- Protect mutating endpoints with anti-forgery validation and origin checks.
- Issue secure cookies with HTTP-only, SameSite=Lax, and HTTPS-only behavior
  outside local development.
- Track failed login attempts per owner and apply a temporary lockout.
- Never expose bootstrap codes, credential private keys, secrets, or passkey
  attestation metadata in responses or logs.

## Acceptance criteria

- When no owner exists, only the request carrying the configured bootstrap code
  can initiate first-owner passkey registration.
- After one owner exists, bootstrap and owner-registration endpoints reject
  all subsequent registration attempts.
- A passkey can be registered and used to establish an authenticated session.
- A failed passkey authentication increments the account attempt counter.
- The account is temporarily locked after repeated failed authentication
  attempts; subsequent attempts remain blocked until the lockout expires.
- Successful authentication resets the failed-attempt state and creates a
  secure, HTTP-only, SameSite session cookie.
- Logout ends the server session.
- Mutating HTTP requests require a valid Origin and anti-forgery token.
- Authentication and bootstrap endpoints never disclose secret or credential
  values in responses or logs.
- Focused server tests cover bootstrap, duplicate registration, passkey
  challenge validation, session creation, logout, CSRF/origin rejection,
  failed attempts, lockout, and lockout expiry.

## Constraints, dependencies, and risks

- IAA-001 establishes ASP.NET Core, PostgreSQL, and server/client boundaries.
- IAA-005 provides server configuration and redaction patterns.
- IAA-71 provides PostgreSQL and container startup; database migrations must
  remain compatible with Docker Compose.
- IAA-007 account persistence is not implemented, so IAA-68 must add only the
  owner/passkey persistence needed for authentication.
- Passkey browser support and HTTPS requirements vary by origin; local
  development must use an approved loopback origin.
- WebAuthn implementation must validate expected origin, relying party ID,
  challenge, signature, user handle, and credential counter.

## Open questions

- None.

## Implementation and verification notes

- Implementation status: complete.
- Added ASP.NET Core Identity passkey registration and authentication using
  WebAuthn, PostgreSQL-backed owner/passkey state, PostgreSQL-backed session
  tickets, origin and anti-forgery checks, and failed-attempt lockout.
- Added Polish passkey setup/login UI and Docker/README configuration guidance.
- Verification: `dotnet build InvestAdvisor.sln --configuration Release`,
  `dotnet format InvestAdvisor.sln --verify-no-changes`,
  `dotnet test tests/Server.Tests/InvestAdvisor.Server.Tests.csproj --configuration Release`,
  and `git diff --check` pass. The server test suite reports 9 passing tests.
