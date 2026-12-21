# IAA-68 Decisions

## 2026-12-21: Passkey as the primary login mechanism

**Decision:** Use passkeys (WebAuthn) rather than passwords or magic links.

**Rationale:** Passkeys provide phishing-resistant authentication and match
the Jira task's preference for passkey or passwordless authentication.

**Consequences:** The implementation needs WebAuthn challenge creation and
verification, passkey public-key storage, and browser registration/login UI.

**Alternatives considered:**

- Password authentication: familiar, but requires password hashing, stronger
  recovery and rotation behavior, and offers weaker phishing resistance.
- Passwordless magic link: avoids passwords, but requires email delivery and
  introduces link and mailbox as security dependencies.

## 2026-12-21: Environment-variable bootstrap code

**Decision:** Read the first-owner bootstrap code from
`InvestAdvisor__Auth__BootstrapCode`.

**Rationale:** Environment variables are already an established deployment
configuration mechanism and keep the bootstrap code outside source control.

**Consequences:** Startup must validate or treat the bootstrap code as optional
only until first-owner setup; bootstrap requests must compare the code without
exposing it.

**Alternatives considered:**

- Excluded local secret file: useful locally but less consistent across Compose
  and remote deployments.
- Log-generated code: useful for bootstrapping, but creates secret disclosure
  risk in container and host logs.
- Appsettings code: violates source-control and secret-handling constraints.

## 2026-12-21: PostgreSQL-backed sessions and credentials

**Decision:** Store owner identity, passkey credentials, failed-attempt state,
and server-side sessions in PostgreSQL.

**Rationale:** PostgreSQL is the canonical persistence choice in IAA-001 and
IAA-71. Server-side sessions avoid putting authentication state in a cookie.

**Consequences:** The implementation needs EF Core/Npgsql mappings and database
migrations. Session and credential data must remain server-only.

**Alternatives considered:**

- In-memory sessions: simple for tests but lose authentication state on restart
  and do not meet durable private-instance behavior.
- Signed/encrypted cookie sessions: avoid database session rows, but keep larger
  authentication state in the browser and provide weaker server-side revocation.
