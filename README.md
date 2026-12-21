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

## Quality checks

```sh
dotnet format InvestAdvisor.sln --verify-no-changes
dotnet build InvestAdvisor.sln --configuration Release
dotnet test InvestAdvisor.sln --configuration Release
```

The same formatting, build, and test checks run in GitHub Actions for pushes
and pull requests.
