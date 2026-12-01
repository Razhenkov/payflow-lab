
# PayFlow Lab — Backend

Backend for PayFlow Lab: a .NET 10 Clean Architecture solution with ASP.NET Core Minimal APIs, PostgreSQL via EF Core, and OpenAPI/Scalar documentation.

Implemented so far:

- Task 001: project foundation and health endpoint.
- Task 002: basic **simulated** purchase workflow against a minimal acquirer simulator.
- Task 003: PostgreSQL persistence of transactions, acquirer responses and processing events (EF Core migrations).

All payment processing is simulated. No real payment network is ever contacted, and only fictional test card numbers are accepted. See `docs/tasks/` for scope.

## Prerequisites

- .NET 10 SDK.
- Docker (Docker Desktop on Windows/macOS). It is used to:
  - run the local PostgreSQL through the root `docker-compose.yml`,
  - run the integration tests (Testcontainers).
- Restore the pinned EF Core CLI once, from `backend/`: `dotnet tool restore`. This installs `dotnet-ef` 10.0.15 from `dotnet-tools.json`.

## Local database

From the repository root:

```bash
cp .env.example .env        # then set POSTGRES_PASSWORD (and the matching connection string)
docker compose up -d        # starts PostgreSQL 17 on POSTGRES_PORT (default 5432)
```

`docker compose` refuses to start if `POSTGRES_DB`, `POSTGRES_USER` or `POSTGRES_PASSWORD` are missing from `.env`. Data is kept in the `postgres-data` volume. To wipe it, run `docker compose down -v`.

## Configuration

The database connection string is read from the configuration key `ConnectionStrings:DefaultConnection`.

- `appsettings.json` contains a non-working placeholder value for local reference only.
- The API does **not** read `.env`. Provide the real value in one of these ways:
  - environment variable `ConnectionStrings__DefaultConnection` (double underscore),
  - user-secrets: `dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<value>" --project src/PayFlowLab.Api`.
- `.env` is excluded by `.gitignore` and must never be committed.

If the connection string is missing when the app starts, `AddInfrastructure` throws a clear `InvalidOperationException` rather than failing silently later.

### Transaction processing and simulator

| Key | Default | Purpose |
|---|---|---|
| `TransactionProcessing:AcquirerTimeoutSeconds` | `10` | How long to wait for the acquirer before marking a transaction `TimedOut` (1–300). |
| `TransactionProcessing:SimulatorBinPrefixes` | `[ "999999" ]` | Card number prefixes accepted as simulated test cards. All other card numbers are rejected. |
| `AcquirerSimulator:DeclineAboveAmount` | `null` | When set, amounts above it are declined with code `51`. `null` approves everything. |

Both sections are validated at startup; invalid values stop the app with an `OptionsValidationException`. Example override: `AcquirerSimulator__DeclineAboveAmount=100`.

Test card numbers must be Luhn-valid and use a simulator prefix, e.g. `9999991234567893`. Only the masked form (`999999******7893`) is stored or returned.

## Database migrations

Migrations live in `src/PayFlowLab.Infrastructure/Persistence/Migrations`.

- **Development:** pending migrations are applied automatically at API startup.
- **Any other environment:** startup never changes the schema. Apply migrations explicitly, from `backend/`:

```bash
dotnet ef database update --project src/PayFlowLab.Infrastructure --startup-project src/PayFlowLab.Infrastructure
# or produce an idempotent SQL script for review / deployment:
dotnet ef migrations script --idempotent --project src/PayFlowLab.Infrastructure --startup-project src/PayFlowLab.Infrastructure
```

The `dotnet ef` design-time factory reads `ConnectionStrings__DefaultConnection` from the environment.

To change the schema, edit the entity configuration in `Persistence/Configurations`, then:

```bash
dotnet ef migrations add <Name> --project src/PayFlowLab.Infrastructure --startup-project src/PayFlowLab.Infrastructure --output-dir Persistence/Migrations
```

A test fails if the model has changes that no migration covers.

## Running the API

From `backend/`, with the database running and the connection string configured:

```bash
dotnet run --project src/PayFlowLab.Api
```

Available endpoints (OpenAPI and Scalar are Development-only):

| Endpoint | Purpose |
|---|---|
| `GET /api/health` | Liveness check. Returns `{ "status": "Healthy" }`. Does not check database connectivity. |
| `POST /api/transactions/purchases` | Creates and authorizes a simulated purchase, and stores it in PostgreSQL. Returns `201` for every processed transaction (approved, declined, failed, timed out); read `status` for the outcome. **Required** `Idempotency-Key` header (1–64 visible ASCII characters, unique per merchant, enforced by the database); a missing key returns `400`. Use a new key per payment attempt and reuse it only to retry: a replay returns `200` with `Idempotent-Replayed: true`, and the same key with a different payload returns `409`. |
| `GET /api/transactions/{id}` | Returns a stored simulated transaction with its acquirer response and processing events, or `404`. |
| `GET /openapi/v1.json` | Generated OpenAPI 3.1 document (native `Microsoft.AspNetCore.OpenApi`). |
| `GET /scalar/v1` | Interactive API reference UI (Scalar). |

Example:

```bash
curl -X POST http://localhost:5000/api/transactions/purchases \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: demo-1" \
  -d '{"merchantId":"MERCH-001","terminalId":"TERM-0001","amount":25.50,"currency":"EUR","cardNumber":"9999991234567893"}'
```

(Use the port printed by `dotnet run`.)

## Running tests

From `backend/`, with Docker running:

```bash
dotnet test
```

- `PayFlowLab.UnitTests`: Domain, Application and Infrastructure unit tests (transaction lifecycle, validation, timeouts, idempotency, simulator). No Docker needed.
- `PayFlowLab.IntegrationTests`:
  - starts one throwaway PostgreSQL 17 container (Testcontainers) and applies the migrations,
  - boots the real API via `WebApplicationFactory<Program>` against that container,
  - tests the repository directly.
  - It needs Docker but not a local PostgreSQL install. The container is removed when the test run ends.

## Building

```bash
dotnet build
```
