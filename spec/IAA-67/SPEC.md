# IAA-67: Configuration and Secret Management

Title and status: IAA-67 configuration and secret management, `implemented`

## Context/problem

IAA-67 requires the server to own configuration and secret storage. The
application does not yet have concrete market-data or LLM providers, so
provider-specific keys and endpoints cannot be selected yet.

## Intended outcome

Provide a reusable, server-owned configuration foundation that supports typed
settings, environment variables, excluded local development secrets, startup
validation, and redaction of sensitive values.

## Scope

- Add reusable ASP.NET Core typed-options registration and validation
  infrastructure for provider settings without introducing provider-specific
  option types.
- Bind registered options through the standard host configuration pipeline.
- Support environment variables and ASP.NET Core User Secrets in local
  development.
- Validate options at startup for explicitly required values and valid formats.
- Keep provider endpoints and API keys outside public application API contracts.
- Redact secret-bearing values from logs and validation errors.
- Add focused server tests for binding, validation, environment overrides, and
  redaction behavior.
- Document configuration and local secret setup.

## Non-goals

- Select concrete market-data or LLM providers.
- Add provider-specific endpoint names, API key names, or provider implementations.
- Expose configuration or secrets through HTTP endpoints.
- Implement authentication, encryption at rest, secret rotation, or an external
  secret vault.
- Add secrets or real provider values to source control or test fixtures.

## Agreed behavior and approach

- Use ASP.NET Core configuration and the Options pattern.
- Use environment variables for deployment configuration.
- Use User Secrets for excluded local secret files; User Secrets must remain
  optional and must not be required for unrelated startup paths.
- Register startup validation with `ValidateOnStart`.
- Provider-specific settings remain open and will be introduced by the tasks that
  implement those providers.
- Configuration values that represent secrets must not be included in exception
  messages or logging output.
- Validation errors identify option section and property names, but never their
  secret values.
- Public HTTP and PWA configuration surfaces must not expose server endpoints or
  secrets.

## Acceptance criteria

- Registered typed options bind from application configuration and environment
  variables; the Development host also loads ASP.NET Core User Secrets.
- An environment variable overrides an application setting using standard ASP.NET
  Core configuration precedence.
- Configuration validation runs during application startup.
- Missing or malformed values fail startup with an explicit validation error
  that names the affected option property and does not reveal a secret value.
- Tests cover at least:
  - successful binding and validation;
  - a missing required value;
  - an invalid format or range;
  - environment-variable precedence;
  - secret redaction in validation errors and logging output.
- Secret values are absent from source control, console logs, test fixtures,
  and validation error text.
- No public application API accepts provider endpoint URLs or secret values.
- Configuration setup is documented for environment variables and local User
  Secrets.

## Constraints, dependencies, and risks

- IAA-001 and IAA-71 are implemented and provide the architecture and server
  foundation.
- User Secrets are supported only by local development; environment variables
  remain the deployment mechanism.
- Concrete provider configuration is deferred until provider tasks exist.
- Validation must not block local startup for provider settings that no provider
  implementation is currently using.
- Debug logging and exception middleware must not serialize option objects that
  contain secrets.

## Open questions

- Concrete provider option names and required provider settings will be decided
  by the corresponding provider implementation tasks.

## Implementation and verification notes

- Implementation status: complete.
- Added `AddValidatedOptions<TOptions>` to bind an options section, apply
  DataAnnotations validation, redact values marked `[Sensitive]` from
  validation failures, and run validation during host startup.
- Added a server `UserSecretsId`; ASP.NET Core's Development configuration
  provider loads local User Secrets automatically. Provider-specific options
  remain deferred until providers are selected.
- Documented local User Secrets and deployment environment-variable setup in
  the README.
- Verification: all 5 server tests pass; `dotnet format
  InvestAdvisor.sln --verify-no-changes` and `git diff --check` pass.
