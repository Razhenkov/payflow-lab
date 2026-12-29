
# PayFlow Lab — Backend

Backend for PayFlow Lab: a .NET 10 Clean Architecture solution with ASP.NET Core Minimal APIs, PostgreSQL via EF Core, and OpenAPI/Scalar documentation.

Implemented so far:

- Task 001: project foundation and health endpoint.
- Task 002: basic **simulated** purchase workflow against a minimal acquirer simulator.
- Task 003: PostgreSQL persistence of transactions, acquirer responses and processing events (EF Core migrations).
- Task 025: Docker Compose development environment (PostgreSQL + API), runnable from the command line or Visual Studio.

All payment processing is simulated. No real payment network is ever contacted, and only fictional test card numbers are accepted. See `docs/tasks/` for scope.

## Prerequisites

- .NET 10 SDK.
- Docker (Docker Desktop on Windows/macOS). It is used to:
  - run the local environment (PostgreSQL + API) through the root `docker-compose.yml`,
  - run the integration tests (Testcontainers).
- Visual Studio 2022 with the container tools, to debug the API inside Docker (optional).
- Restore the pinned EF Core CLI once, from `backend/`: `dotnet tool restore`. This installs `dotnet-ef` 10.0.15 from `dotnet-tools.json`.

## Local environment (Docker Compose)

PostgreSQL and the API run together from the repository-root `docker-compose.yml`. All settings come from `.env`.

1. **Create `.env` (one time).** From the repository root:

   ```bash
   cp .env.example .env        # PowerShell: Copy-Item .env.example .env
   ```

   Set `POSTGRES_PASSWORD`. That is the **only** place the password is defined: compose builds the API's connection string from the `POSTGRES_*` values. `.env` is git-ignored and must never be committed.

2. **Start it**, either way:
   - **Visual Studio:** open `backend/PayFlowLab.slnx`, set **docker-compose** as the startup project and press **F5**.
     - Visual Studio builds the API image and starts PostgreSQL and the API.
     - It attaches the debugger to the API inside its container and opens Scalar.
   - **Command line**, from the repository root:

     ```bash
     docker compose up -d --build
     ```

3. **Use it:**
   - The API is at `http://localhost:8080` (`API_PORT`). Scalar: `http://localhost:8080/scalar/v1`.
   - The container runs in **Development**, so pending migrations are applied at startup.
   - PostgreSQL is reachable from your machine on `localhost:5432` (`POSTGRES_PORT`), e.g. for a SQL client.

**Notes:**
- `docker compose` refuses to start if `POSTGRES_DB`, `POSTGRES_USER` or `POSTGRES_PASSWORD` are missing from `.env`.
- Data is kept in the `postgres-data` volume. `docker compose down` keeps it; `docker compose down -v` wipes it.
- The password is applied when the volume is first created. After changing it, run `docker compose down -v`.
- The API container gets the password as an environment variable, which `docker inspect` can show. That is acceptable for local development only.

### Running the API outside Docker

To run the API directly (`dotnet run`, or a Visual Studio **http**/**https** profile), start only the database:

```bash
docker compose up -d postgres
```

The API then needs the connection string itself, because only compose reads `.env`. Set the `ConnectionStrings__DefaultConnection` environment variable in the shell that starts the API. For example, in PowerShell from `backend/`:

```powershell
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=payflowlab;Username=postgres;Password=<POSTGRES_PASSWORD from .env>"
dotnet run --project src/PayFlowLab.Api
```

Don't put the password in `appsettings*.json` or `launchSettings.json`: both are committed.

## Configuration

The database connection string is read from the configuration key `ConnectionStrings:DefaultConnection`.

- In Docker Compose it is set by `docker-compose.yml` from `.env`.
- `appsettings.json` contains a non-working placeholder value for local reference only.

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

Start it with Docker Compose (see [Local environment](#local-environment-docker-compose)) or [outside Docker](#running-the-api-outside-docker).

Available endpoints (OpenAPI and Scalar are Development-only):

| Endpoint | Purpose |
|---|---|
| `GET /api/health` | Liveness check. Returns `{ "status": "Healthy" }`. Does not check database connectivity. |
| `POST /api/transactions/purchases` | Creates and authorizes a simulated purchase, and stores it in PostgreSQL. Returns `201` for every processed transaction (approved, declined, failed, timed out); read `status` for the outcome. **Required** `Idempotency-Key` header (1–64 visible ASCII characters, unique per merchant, enforced by the database); a missing key returns `400`. Use a new key per payment attempt and reuse it only to retry: a replay returns `200` with `Idempotent-Replayed: true`, and the same key with a different payload returns `409`. |
| `GET /api/transactions/{id}` | Returns a stored simulated transaction with its acquirer response and processing events, or `404`. |
| `POST /api/merchants`, `GET /api/merchants`, `GET /api/merchants/{merchantId}`, `PUT /api/merchants/{merchantId}` | Create (server-generated GUID), list (cursor paging, `status`, `search`), get and update fictional merchants. |
| `POST /api/merchants/{merchantId}/suspend`, `.../activate` | Suspend or reactivate a merchant (idempotent). Purchases for unknown or suspended merchants return `422` with an error on `merchantId`. |
| `GET /openapi/v1.json` | Generated OpenAPI 3.1 document (native `Microsoft.AspNetCore.OpenApi`). |
| `GET /scalar/v1` | Interactive API reference UI (Scalar). |

Example:

```bash
curl -X POST http://localhost:8080/api/transactions/purchases \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: demo-1" \
  -d '{"merchantId":"11111111-1111-7111-8111-111111111111","terminalId":"TERM-0001","amount":25.50,"currency":"EUR","cardNumber":"9999991234567893"}'
```

The merchant must exist and be active. In Development the API seeds two fictional merchants: `11111111-1111-7111-8111-111111111111` (Simulated Coffee Shop) and `22222222-2222-7222-8222-222222222222` (Simulated Bookstore).

(Port `8080` is the Docker Compose default. When running outside Docker, use the port printed by `dotnet run`.)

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
