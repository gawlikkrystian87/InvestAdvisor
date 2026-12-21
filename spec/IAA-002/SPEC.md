# IAA-002: Repository and Containerized Development

Title and status: IAA-002 repository and containerized development, `implemented`

## Context/problem

The repository contains architecture decisions but no runnable application
foundation. Contributors need a reproducible, typed workspace, quality
commands, and container startup that also supports future server, PWA,
database, application, domain, and infrastructure work.

## Intended outcome

Establish a clean .NET monorepo with ASP.NET Core server, Blazor PWA client,
PostgreSQL, tests, quality configuration, environment templates, and documented
one-command startup.

## Scope

- Create the repository structure from the IAA-001 architecture.
- Add ASP.NET Core server and Blazor PWA client foundation projects.
- Add application, domain, and infrastructure class-library projects.
- Add focused test projects for domain, application, infrastructure, and server.
- Configure formatting and automated quality checks.
- Add Dockerfiles, Docker Compose, and environment configuration examples.
- Document local startup and quality commands.

## Non-goals

- Implement portfolio, tax, authentication, provider, or PWA feature behavior.
- Add secrets, personal financial data, or provider credentials.
- Publish a remote access tunnel or reverse proxy.
- Implement database migrations beyond the PostgreSQL development service.

## Agreed behavior and approach

- Use the IAA-001 decisions: ASP.NET Core, Blazor PWA, and PostgreSQL.
- The architecture baseline calls for a separated server, client, application,
  domain, and infrastructure structure and Docker Compose deployment.
- The acceptance criteria require supported versions and documented one-command
  local startup.
- Target .NET 10 and PostgreSQL 19, and keep both on their latest supported
  patches.
- Package the Blazor PWA static assets in the ASP.NET Core server container.
- Use Docker Compose for one-command local startup; keep PostgreSQL private to
  the Compose network with no published database port.
- Use environment variables for environment-specific configuration and do not
  require secret values for local startup.

## Acceptance criteria

- A clean checkout starts the server, PWA assets, and PostgreSQL with one
  documented Compose command.
- Development and production images use supported LTS/stable .NET and
  PostgreSQL versions.
- Containers contain no secrets or personal data.
- Technical files and documentation use English; PWA UI text remains Polish.
- `dotnet build` and `dotnet test` cover the complete solution and pass.
- Repository automation runs build and test quality checks.

## Constraints, dependencies, and risks

- IAA-001 is implemented and supplies the architecture baseline.
- PostgreSQL is not published to a host port.
- Docker startup must not depend on external secret services.
- PWA offline behavior is deferred to IAA-057.
- Container and SDK versions should be kept aligned.

## Open questions

- None.

## Implementation and verification notes

- Implementation status: complete.
- Verification: `dotnet format --verify-no-changes`, Release build, and the
  health endpoint integration test pass. Compose configuration and both
  startup-script syntax checks pass. The production server and Blazor PWA
  publish together and were smoke-tested locally.
- Docker runtime verified on 2026-12-21: `scripts/dev-up.ps1 -d` built and
  started the application and PostgreSQL 19 containers; PostgreSQL reported
  healthy, `/health` returned HTTP 200, and `/` returned the InvestAdvisor PWA
  page with HTTP 200. Containers were stopped with Compose `down`; the named
  PostgreSQL volume was retained.
