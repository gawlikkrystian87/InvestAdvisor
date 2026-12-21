# ADR-002: Primary Database

- Status: Accepted
- Date: 2026-12-21

## Context

The server needs a durable source of truth for transactions, accounts,
calculation results, configuration references, and audit metadata. It must
operate locally and remain portable to Azure.

## Decision

Use PostgreSQL as the primary database.

## Consequences

- PostgreSQL uses a persistent Docker volume in local deployments.
- Schema changes use migrations owned by the server.
- Database ports are not published outside the application network.
- PostgreSQL backups can be performed and restored by server operations.
- EF Core or an equivalent server-side data access layer owns SQL and mapping.

## Alternatives considered

- SQLite: simpler for a small local deployment, but offers weaker concurrency,
  migration, and Azure compatibility.
- SQL Server: good .NET integration and Azure options, but heavier local
  container cost and licensing considerations.
