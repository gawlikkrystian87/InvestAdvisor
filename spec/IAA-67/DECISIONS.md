# Decisions

## Confirmed decisions

### 2026-12-21: Framework-only provider configuration

**Decision:** IAA-67 will implement the configuration framework only. It will
add typed ASP.NET Core options, secret storage sources, startup validation, and
redaction infrastructure, but it will not invent concrete market-data or LLM
provider names or endpoints.

**Rationale:** No concrete provider or LLM provider has been selected, and
provider-specific settings belong with the provider implementation tasks.

**Consequences:** The spec leaves provider-specific option sections and required
values open. It still requires a reusable mechanism and tests that demonstrate
startup validation and secret redaction.

### 2026-12-21: Secret sources

**Decision:** Use environment variables for deployment and ASP.NET Core User
Secrets for the excluded local development secret file.

**Rationale:** This satisfies the task's requirement to support environment
variables or an excluded local secret file while using the standard .NET host
configuration pipeline.

**Consequences:** Add local setup documentation and verify that User Secrets
remain excluded from source control. Provider implementations can bind additional
secret properties through the same configuration pipeline.

## Open questions

- Concrete provider option names and required provider settings remain deferred
  to the corresponding provider implementation tasks.
