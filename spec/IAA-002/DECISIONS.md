# Decisions

## Confirmed decisions

### 2026-12-21: Runtime and database versions

**Decision:** Target .NET 10 and PostgreSQL 19.

**Rationale:** The developer selected these versions. Microsoft's lifecycle
page lists .NET 10 as active LTS with support through November 14, 2028.
PostgreSQL's official versioning page lists PostgreSQL 19 as supported through
November 19, 2031.

**Consequences:** Projects and runtime images target .NET 10 and PostgreSQL 19.
Keep both on current supported servicing releases. The support status was
verified on 2026-12-21 against:

- Microsoft, [.NET and .NET Core Support Policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
- PostgreSQL Global Development Group, [Versioning Policy](https://www.postgresql.org/support/versioning/)

### 2026-12-21: PWA packaging

**Decision:** Serve Blazor PWA static assets from the ASP.NET Core server
container.

**Rationale:** The developer chose a single server container for the PWA and
API.

**Consequences:** Compose runs one application container plus PostgreSQL; the
client assets are published into the server's static web root.

### Inherited from IAA-001: Application architecture

**Decision:** Use ASP.NET Core, Blazor PWA, PostgreSQL, and Docker Compose.

**Rationale:** These are the approved architecture and database choices
recorded in IAA-001.

**Consequences:** IAA-002 establishes the repository and Compose foundation
within this architecture.

## Open questions

- None.
