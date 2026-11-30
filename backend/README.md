
# PayFlow Lab — Backend

Backend for PayFlow Lab: a .NET 10 Clean Architecture solution with ASP.NET Core Minimal APIs, PostgreSQL via EF Core, and OpenAPI/Scalar documentation.

Implemented so far:

- Task 001: project foundation and health endpoint.
- Task 002: basic **simulated** purchase workflow against a minimal acquirer simulator. Transactions are kept **in memory** and are lost on restart; PostgreSQL persistence arrives in Task 003.

All payment processing is simulated. No real payment network is ever contacted, and only fictional test card numbers are accepted. See `docs/tasks/` for scope.

## Prerequisites

- .NET 10 SDK.
- PostgreSQL is **not required** to run or test yet: nothing connects to Postgres at startup, and transactions are stored in memory.

## Configuration

The database connection string is read from configuration key `ConnectionStrings:DefaultConnection`.

- `appsettings.json` contains a non-working placeholder value for local reference only.
- Override it for real use via the environment variable `ConnectionStrings__DefaultConnection` (double underscore).
- A root `.env.example` documents this variable. Copy it to `.env` and fill in real local values — `.env` is already excluded by `.gitignore` and must never be committed.

If the connection string is missing when the app starts, `AddInfrastructure` throws a clear `InvalidOperationException` rather than failing silently later.

### Transaction processing and simulator

| Key | Default | Purpose |
|---|---|---|
| `TransactionProcessing:AcquirerTimeoutSeconds` | `10` | How long to wait for the acquirer before marking a transaction `TimedOut` (1–300). |
| `TransactionProcessing:SimulatorBinPrefixes` | `[ "999999" ]` | Card number prefixes accepted as simulated test cards. All other card numbers are rejected. |
| `AcquirerSimulator:DeclineAboveAmount` | `null` | When set, amounts above it are declined with code `51`. `null` approves everything. |

Both sections are validated at startup; invalid values stop the app with an `OptionsValidationException`. Example override: `AcquirerSimulator__DeclineAboveAmount=100`.

Test card numbers must be Luhn-valid and use a simulator prefix, e.g. `9999991234567893`. Only the masked form (`999999******7893`) is stored or returned.

## Running the API

From `backend/`:

```bash
dotnet run --project src/PayFlowLab.Api
```

Available endpoints (OpenAPI and Scalar are Development-only):

| Endpoint | Purpose |
|---|---|
| `GET /api/health` | Liveness check. Returns `{ "status": "Healthy" }`. Does not check database connectivity. |
| `POST /api/transactions/purchases` | Creates and authorizes a simulated purchase. Returns `201` for every processed transaction (approved, declined, failed, timed out) — read `status`. Optional `Idempotency-Key` header: a replay returns `200` with `Idempotent-Replayed: true`; the same key with a different payload returns `409`. |
| `GET /api/transactions/{id}` | Returns a simulated transaction with its acquirer response and processing events, or `404`. |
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

From `backend/`:

```bash
dotnet test
```

- `PayFlowLab.UnitTests` — Domain, Application and Infrastructure unit tests (transaction lifecycle, validation, timeouts, idempotency, simulator).
- `PayFlowLab.IntegrationTests` — boots the real API via `WebApplicationFactory<Program>` and exercises the health and transaction endpoints. Does not require a local PostgreSQL instance.

## Building

```bash
dotnet build
```
