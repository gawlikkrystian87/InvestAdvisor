# ADR-001: Application Framework

- Status: Accepted
- Date: 2026-12-21

## Context

The application must run on desktop and mobile browsers, use server-side
portfolio logic, support a PWA, and implement deterministic financial
calculations. The framework choice must fit local containers and future Azure
deployment.

## Decision

Use ASP.NET Core for the server and Blazor PWA for the browser client.

## Consequences

- C# `decimal` is available for financial calculations.
- One strongly typed ecosystem serves APIs, domain services, and PWA state.
- Docker images and ASP.NET hosting remain available for local and Azure
  deployment.
- Blazor PWA build, service-worker, and caching behavior must be covered by
  later PWA tasks.

## Alternatives considered

- TypeScript with FastAPI: mixed runtimes and language ecosystems.
- Node.js with Next.js: strong web ecosystem, but financial decimal handling
  requires carefully selected libraries.
- Node.js with SvelteKit: lightweight client and server, but less established
  alignment with the selected C# domain stack.
