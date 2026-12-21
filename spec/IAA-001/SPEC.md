# IAA-001: Establish Architecture and ADRs

Title and status: IAA-001 architecture baseline, `implemented`

## Context/problem

IAA-001 establishes the architecture required before implementation of the
portfolio, tax, market-data, news, education, chat, MCP, PWA, and deployment
features.

## Intended outcome

Provide a contributor-readable architecture with explicit module boundaries,
runtime responsibilities, persistence, deployment, extension contracts, and
enforceable rules for P-1 and P-6.

## Scope

- Record framework, database, PWA, and hosting decisions as ADRs.
- Document server, client, database, background jobs, and external integrations.
- Define module boundaries and extension points.
- Document local Docker Compose deployment and Cloudflare remote access.
- Define repository layout and contributor guidance.

## Non-goals

- Implement application code, database migrations, or containers.
- Choose a production market-data or LLM provider.
- Implement authentication, encryption, or backup behavior.

## Agreed behavior and approach

- Use ASP.NET Core for the server and Blazor PWA for the browser client.
- Use PostgreSQL as the primary database.
- Package the application with Docker Compose for local installation.
- Use Cloudflare Tunnel and Cloudflare Access as the default remote-access
  option; Tailscale or WireGuard remain supported alternatives.
- Keep financial calculations in deterministic server-side domain services.
- Keep provider and integration implementations behind interfaces.

## Acceptance criteria

- The architecture document identifies server, client, database, background
  jobs, external integrations, and data flow.
- ADRs exist for framework, database, PWA, and local/remote hosting choices.
- P-1 is enforced by a documented boundary: only tested domain calculation
  services produce financial numbers; the LLM may only select or describe
  existing calculation results.
- P-6 is enforced by documented interfaces and adapter boundaries for brokers,
  market-data providers, and LLM providers.
- A contributor can identify locations and contracts for a broker importer,
  market-data provider, LLM provider, or lesson.

## Constraints, dependencies, and risks

- P-1 requires decimal types and test coverage for deterministic calculations.
- P-5 requires portfolio data to remain on user-controlled infrastructure.
- PWA data can cache for offline use, but PostgreSQL remains the source of truth.
- Cloudflare is optional and must not replace application authentication.
- Docker Compose must avoid exposed database ports and secrets in source control.

## Open questions

- None.

## Implementation and verification notes

- Implementation status: complete for architecture documentation.
- Verification: architecture and ADR documents provide all required acceptance
  items, and links/repository paths are internally consistent.
