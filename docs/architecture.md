# InvestAdvisor Architecture

## Status

Architecture baseline for IAA-001.

## Runtime overview

InvestAdvisor uses a server-centric deployment:

- **Blazor PWA client:** responsive, installable browser interface that works
  with desktop and mobile browsers. It is also responsible for offline cache,
  local UI state, and progress display.
- **ASP.NET Core server:** authentication, API, application services,
  deterministic calculations, provider orchestration, and MCP host integration.
- **PostgreSQL:** server-side source of truth for portfolio data, transactions,
  calculations, configuration references, and audit metadata.
- **Background jobs:** imports, external market-data refresh, exports, backups,
  notifications, and long-running analysis run outside HTTP request lifetimes.
- **External integrations:** broker exports, market-data and news providers,
  LLM providers, optional Cloudflare services, and optional push services.

```text
Blazor PWA --> ASP.NET Core API --> Application services
                                      |
                                      +--> PostgreSQL
                                      +--> Provider adapters
                                      +--> Background job queue
                                      +--> MCP host (local only)

Provider adapters --> Broker files, market/news APIs, LLM APIs
```

The PWA reads and changes portfolio state through the server. Browser storage is
a cache and never the source of truth.

## Repository layout

```text
src/
  Client/                 # Blazor PWA
  Server/                 # ASP.NET Core host, APIs, authentication
  Application/            # use cases and application contracts
  Domain/                 # accounts, transactions, calculations, tax rules
  Infrastructure/         # PostgreSQL, provider adapters, jobs
tests/
  Domain.Tests/
  Application.Tests/
  Infrastructure.Tests/
  Server.Tests/
docs/
  architecture.md
  adrs/
deploy/
  compose.yaml
  env.example
```

The exact project names may be refined within this boundary. A module must not
depend on UI or infrastructure types unless the dependency direction points
from infrastructure inward.

## Module boundaries

| Module | Responsibility | Public boundary |
| --- | --- | --- |
| Portfolio | Accounts, holdings, positions, import state | Portfolio application operations and domain entities |
| Tax | Deterministic Polish tax calculations | `ICalculationService` implementations |
| Market data | Quotes and instrument metadata | `IMarketDataProvider` |
| News | News retrieval and source attribution | `INewsProvider` |
| Education | Lessons and glossary content | Static lesson repository |
| Chat | Conversation orchestration and explanations | `ILLMProvider` and calculation-result context |
| MCP | Local external-agent host | Local loopback-only MCP host |
| Broker import | Parse broker-specific files | `IBrokerImporter` |

Dependencies between modules flow through application and domain contracts.
Adapters implement contracts and contain vendor-specific behavior.

## P-1: deterministic financial numbers

P-1 is an enforceable architecture rule:

- Every amount, return, limit, fee, tax result, and other financial number
  originates in a pure or deterministic domain/calculation service.
- Calculation services accept explicit decimal values and data provenance.
- Calculation results include inputs and the rule or calculation identifier
  needed for P-2 and P-3 explanations.
- Unit tests cover normal, boundary, rounding, and invalid-input cases.
- The LLM receives calculation results and may select, combine, or describe
  them. It must not receive instructions or freedom to create financial
  numbers outside verified calculation results.
- API or chat responses containing a financial number must be traceable to a
  calculation result created by server code in the same conversation/request.

Code review and tests must reject provider or LLM code that computes or fabricates
financial results.

## P-6: replaceable integrations

P-6 is an enforceable architecture rule:

- A broker, market-data provider, news provider, or LLM provider is an adapter
  implementing an application contract.
- Provider-specific models and SDK behavior remain inside the adapter.
- Domain, application, and client code never import provider SDK types.
- Configuration identifies enabled providers, but provider endpoints and secrets
  are server-side configuration only.
- Adding or replacing an adapter requires no domain, tax, chat, or PWA changes
  unless the contract itself intentionally gains a capability.

## Extension contracts

### Broker importer

Implement `IBrokerImporter`:

```text
Detect(file)
MapPreview(file) -> ImportPreview
Parse(file) -> NormalizedOperations
```

Place a broker implementation under `src/Infrastructure/Imports/Brokers/<broker>/`.
Register the implementation in dependency injection. The shared import workflow
must remain provider-independent.

### Market-data provider

Implement `IMarketDataProvider` and provider-specific result mapping. Put adapters
under `src/Infrastructure/MarketData/<provider>/`. Domain code receives only
normalized instruments and quotes with provenance and timestamps.

### LLM provider

Implement `ILLMProvider` for generation and stream lifecycle. Put provider SDK
code under `src/Infrastructure/LLM/<provider>/`. The provider receives only
approved prompt context and may not execute arbitrary calculations or network
tools.

### Lesson

Add lesson content and metadata under `src/Client/Content/Lessons/` or its
server-backed lesson repository. Lessons use stable identifiers and can be
resolved by the education module without provider or code changes.

## Database and persistence

PostgreSQL is the primary and only long-term portfolio store. ASP.NET Core
repositories and EF Core migrations own schema access. The database is not
exposed to the public network or the PWA.

Sensitive configuration and provider secrets are environment variables or secret
files outside source control. Portfolio database exports are performed only
through explicit server operations.

## Background jobs

HTTP handlers must return within the 90-second application limit. Imports,
market-data refresh, backups, exports, notifications, and expensive analysis
must use a server-side job queue or scheduled worker. Jobs expose stable status
and progress records without logging private payloads.

Chat streaming may maintain an HTTP response as data arrives.

## Local and remote deployment

Docker Compose starts the PWA/static assets, ASP.NET Core server, PostgreSQL,
and optional workers. PostgreSQL uses a persistent named volume. The server
binds to a private local network and optional loopback interface; database ports
are not published.

### Cloudflare Tunnel default

Use Cloudflare Tunnel and Cloudflare Access for remote phone access. The tunnel
does not terminate application authentication:

- Cloudflare validates edge access.
- The ASP.NET Core server cryptographically validates the Access JWT/audience,
  issuer, and expiry using configured keys.
- `X-Forwarded-*` headers are never identity evidence.
- Secure, HttpOnly, SameSite session cookies and origin checks protect sessions.

### Alternative VPN options

Tailscale or WireGuard may replace Cloudflare while preserving the same server
authentication boundary. VPN deployments must not expose PostgreSQL or the local
MCP endpoint.

## External integrations and security boundaries

- External endpoints and providers are configured on the server.
- The server denies unconfigured destinations and protects against SSRF.
- MCP is available only on the local machine and is not exposed through Tunnel,
  reverse proxies, or public APIs.
- LLM context excludes account numbers and identifying data unless the
  configured provider explicitly receives only the minimum response context.
- Secrets and full chat transcripts are excluded from source, normal logs, and
  default telemetry.

## Offline behavior

The PWA caches interface assets, lessons, glossary data, and the latest
server-confirmed portfolio snapshot. Chat, quotes, and recalculation require
server connectivity and must communicate this state clearly. PostgreSQL remains
authoritative after reconnect.
