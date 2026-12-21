# Decisions

## Confirmed decisions

### 2026-12-21: Application framework

**Decision:** Use ASP.NET Core for the server and Blazor PWA for the browser
client.

**Rationale:** The team selected a strongly typed .NET ecosystem. C# `decimal`
supports the decimal arithmetic required for financial calculations.

**Consequences:** Server and client share C# types and validation conventions,
and PWA behavior must be designed for offline and installability requirements.

### 2026-12-21: Primary database

**Decision:** Use PostgreSQL as the primary database.

**Rationale:** PostgreSQL provides migrations, transactional integrity,
database backups, JSON support, and compatibility with local and Azure hosting.

**Consequences:** Deployments include a PostgreSQL container and persistent
volume. Database access is isolated behind server-side repositories.

### 2026-12-21: Remote access default

**Decision:** Use Docker Compose for the local deployment and Cloudflare Tunnel
+ Cloudflare Access as the default remote-access option.

**Rationale:** Docker Compose provides a one-command container deployment.
Cloudflare Tunnel avoids incoming router ports and is the requirements'
default remote-access model.

**Consequences:** Tailscale and WireGuard remain documented alternatives.
Cloudflare identity is never the application identity source; the server
performs its own authentication and cryptographic Access-token validation.

## Open questions

- None.
