# sample-healthchecks

[![Build & Test](https://github.com/gordon-hung/sample-healthchecks/actions/workflows/build.yml/badge.svg)](https://github.com/gordon-hung/sample-healthchecks/actions/workflows/build.yml) [![Ask DeepWiki](https://img.shields.io/badge/Ask-DeepWiki-blue)](https://deepwiki.com/gordon-hung/sample-healthchecks) [![codecov](https://codecov.io/github/gordon-hung/sample-healthchecks/graph/badge.svg)](https://codecov.io/github/gordon-hung/sample-healthchecks) [![Quality gate status](https://sonarcloud.io/api/project_badges/measure?project=gordon-hung_sample-healthchecks&metric=alert_status)](https://sonarcloud.io/summary/new_code?id=gordon-hung_sample-healthchecks) [![OSV-Scanner](https://github.com/gordon-hung/sample-healthchecks/actions/workflows/osv-scanner.yml/badge.svg)](https://github.com/gordon-hung/sample-healthchecks/actions/workflows/osv-scanner.yml)

**English** | [繁體中文](README.zh-TW.md)

An ASP.NET Core Web API that reports the health of itself and its dependencies, built on [AspNetCore.Diagnostics.HealthChecks](https://github.com/Xabaril/AspNetCore.Diagnostics.HealthChecks), with a dashboard that shows the current state and recent history.

## Health checks

| Check | What it tests | When it fails |
|---|---|---|
| `healthcheck-example-memory` | The app has allocated at most 500 MB of managed memory | `Unhealthy` |
| `healthcheck-example-postgres` | PostgreSQL answers a query | `Unhealthy` |
| `healthcheck-example-redis` | Redis answers a ping | `Unhealthy` |
| `healthcheck-example-mongodb` | MongoDB answers within 5 seconds | `Unhealthy` |
| `healthcheck-example-external-url` | The site in `ExternalUrl` answers within 5 seconds | `Degraded`: the site is outside the app's control |

`/health` returns `200` for `Healthy` and `Degraded`, and `503` for `Unhealthy`.

## Endpoints

| Path | Description |
|---|---|
| `/health` | Result of every check, as JSON |
| `/healthui` | Dashboard, refreshed every 5 seconds |
| `/api/info` | Host, environment, version and client address |
| `/swagger` | API documentation (Development only) |

## Getting started

Prerequisites: [.NET 11 SDK](https://dotnet.microsoft.com/download) and Docker.

1. Choose local passwords. `.env` is ignored by git; use letters and digits only.

   ```bash
   cp .env.example .env
   ```

2. Start PostgreSQL, MongoDB and Redis (ports `5432`, `27017` and `6379` must be free).

   ```bash
   docker compose up -d
   ```

3. Give the app the same passwords through [user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets), which are stored outside the repository.

   ```bash
   cd src/SampleHealthChecks.WebApi
   dotnet user-secrets set "ConnectionStrings:postgres" "Server=localhost;Database=root;User Id=root;Password=<POSTGRES_PASSWORD>"
   dotnet user-secrets set "ConnectionStrings:mongodb" "mongodb://root:<MONGO_PASSWORD>@localhost:27017/?authSource=admin"
   dotnet user-secrets set "ConnectionStrings:redis" "localhost,password=<REDIS_PASSWORD>,abortConnect=false,connectTimeout=3000"
   ```

4. Run the app and open `https://localhost:5001/healthui`. Stop a container to see its check fail.

   ```bash
   dotnet run --launch-profile SampleHealthChecks.WebApi
   ```

Without the passwords the app still starts, and the three database checks report `Unhealthy`.

## Tests

```bash
dotnet test
```

The tests need no database and no network: the app runs in memory, the database checks are substituted and the external site is a stub.

## For AI agents

See [AGENTS.md](AGENTS.md) for repository conventions and commands.
