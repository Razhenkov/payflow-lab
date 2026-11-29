
# PayFlow Lab — Backend

Initial backend foundation for PayFlow Lab: a .NET 10 Clean Architecture solution with ASP.NET Core Minimal APIs, PostgreSQL via EF Core, and OpenAPI/Scalar documentation.

No business features (merchants, transactions, acquirer simulation, etc.) are implemented yet — see `docs/tasks/001-initial-backend-setup/` for scope.

## Prerequisites

- .NET 10 SDK.
- PostgreSQL is **not required** to run or test this task — the health endpoint does not touch the database, and nothing connects to Postgres at startup.

## Configuration

The database connection string is read from configuration key `ConnectionStrings:DefaultConnection`.

- `appsettings.json` contains a non-working placeholder value for local reference only.
- Override it for real use via the environment variable `ConnectionStrings__DefaultConnection` (double underscore).
- A root `.env.example` documents this variable. Copy it to `.env` and fill in real local values — `.env` is already excluded by `.gitignore` and must never be committed.

If the connection string is missing when the app starts, `AddInfrastructure` throws a clear `InvalidOperationException` rather than failing silently later.

## Running the API

From `backend/`:

```bash
dotnet run --project src/PayFlowLab.Api
```

In the Development environment, the following are available:

| Endpoint | Purpose |
|---|---|
| `GET /api/health` | Liveness check. Returns `{ "status": "Healthy" }`. Does not check database connectivity. |
| `GET /openapi/v1.json` | Generated OpenAPI 3.1 document (native `Microsoft.AspNetCore.OpenApi`). |
| `GET /scalar/v1` | Interactive API reference UI (Scalar). |

## Running tests

From `backend/`:

```bash
dotnet test
```

- `PayFlowLab.UnitTests` — Application/Domain unit tests.
- `PayFlowLab.IntegrationTests` — boots the real API via `WebApplicationFactory<Program>` and exercises `GET /api/health`. Does not require a local PostgreSQL instance.

## Building

```bash
dotnet build
```
