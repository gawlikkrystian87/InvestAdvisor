# InvestAdvisor

InvestAdvisor is a self-hosted investment analysis application. Its architecture
and module boundaries are described in [docs/architecture.md](docs/architecture.md).

## Requirements

- .NET 10 SDK for local development
- Docker Engine with Docker Compose

## Start the local stack

On Windows PowerShell:

```powershell
.\scripts\dev-up.ps1
```

On Linux or macOS:

```sh
sh scripts/dev-up.sh
```

The startup script generates a local PostgreSQL password in the ignored
`deploy/secrets/` directory. Docker Compose builds the ASP.NET Core server with
the Blazor PWA assets, starts PostgreSQL 19, and serves the application at
<http://localhost:8080>. The database is available only on the private Compose
network; the application binds to the local machine. Use `-d` (PowerShell) or
`-d` (shell) to run the services in the background. Stop them with
`docker compose --env-file deploy/env.example -f deploy/compose.yaml down`.

## Local development

Run the API server and the PWA development server in separate terminals:

```sh
dotnet run --project src/Server
```

```sh
dotnet run --project src/Client
```

### Local configuration and secrets

The server loads configuration from the standard ASP.NET Core providers.
Environment variables are suitable for deployment. In Development, ASP.NET
Core User Secrets are enabled for the server project and kept outside the
repository.

Use the section and property names defined by the typed options for the feature
you are configuring:

```powershell
dotnet user-secrets set "OptionsSection:Property" "your-local-value" --project src/Server
$env:OptionsSection__Property = "your-deployment-value"
```

Replace the example names and values locally; never commit actual credentials.
Secret option properties should be marked with `[Sensitive]` so validation
failures redact their values. Register each feature's options through
`AddValidatedOptions<TOptions>` to bind its section and validate it at startup.
Provider-specific sections will be added by the provider implementation tasks.

### Owner passkey setup

Set a secret bootstrap code before the first owner is registered:

```powershell
$env:InvestAdvisor__Auth__BootstrapCode="replace-with-a-random-code"
dotnet run --project src/Server
```

Docker Compose reads `BOOTSTRAP_CODE` from `deploy/env.example` by default.
Replace `change-me` with a random value before starting the stack. The
bootstrap code is accepted only until the first passkey owner is registered.

## Quality checks

```sh
dotnet format InvestAdvisor.sln --verify-no-changes
dotnet build InvestAdvisor.sln --configuration Release
dotnet test InvestAdvisor.sln --configuration Release
```

The same formatting, build, and test checks run in GitHub Actions for pushes
and pull requests.
