# ADR-004: Local Hosting and Remote Access

- Status: Accepted
- Date: 2026-12-21

## Context

The server must run on user-controlled hardware or an Azure environment selected
by the user. Remote access must work without router port forwarding.

## Decision

Use Docker Compose for a one-command local deployment. Use Cloudflare Tunnel
and Cloudflare Access as the default remote-access option.

## Consequences

- A deployment includes server, PWA assets, PostgreSQL, and optional workers.
- Cloudflare provides edge TLS and access policy for the default path.
- The server independently authenticates users and cryptographically validates
  Cloudflare Access identity tokens.
- Database ports are private and incoming router ports remain closed.
- Tailscale or WireGuard remain supported alternatives.

## Alternatives considered

- Tailscale: simple zero-port VPN with managed coordination, but requires a
  Tailscale identity/network.
- WireGuard: fully user-managed VPN, but requires more key and network setup.
- Direct router forwarding: rejected because it does not meet the no-incoming-
  ports requirement.
