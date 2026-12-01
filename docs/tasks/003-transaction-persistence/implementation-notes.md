
# Implementation Notes — Task 003: Transaction Persistence and Retrieval

**Task ID:** 003
**Status:** In Review
**Implemented:** 2026-11-30
**Branch:** `feature/transactions-persistence`

---

## 1. Summary

Transactions are now stored in **PostgreSQL** through EF Core, replacing the in-memory store from Task 002.

- `EfTransactionRepository` implements the existing `ITransactionRepository`. Handlers, endpoints and API contracts are unchanged.
- The schema is created by the `InitialTransactions` migration:
  - `transactions`,
  - `transaction_events`, keyed by `(transaction_id, sequence)`,
  - a unique filtered index on `(merchant_id, idempotency_key)`.
- Migrations are applied automatically at startup in Development only.
- A minimal root `docker-compose.yml` runs PostgreSQL locally.
- Integration tests run against a real PostgreSQL 17 through Testcontainers.
- Added during review: the `Idempotency-Key` header is now **required** on `POST /api/transactions/purchases` (see §3.9).

---

## 2. Files

### Created

**Infrastructure**
- `Persistence/Configurations/TransactionConfiguration.cs` — Fluent API mapping (snake_case, enums as strings, complex types, owned events, `xmin` concurrency token, indexes)
- `Persistence/DatabaseMigrationExtensions.cs` — `ApplyDatabaseMigrationsAsync`
- `Persistence/Migrations/20261130102617_InitialTransactions.cs` (+ `.Designer.cs`, `PayFlowLabDbContextModelSnapshot.cs`)
- `Transactions/EfTransactionRepository.cs`

**Tests**
- `IntegrationTests/Infrastructure/PostgresDatabase.cs` — shared Testcontainers instance, migrated once
- `IntegrationTests/Persistence/EfTransactionRepositoryTests.cs` (10 tests)
- `IntegrationTests/Persistence/MigrationTests.cs` (2 tests)

**Tooling and environment**
- `backend/dotnet-tools.json` — pins `dotnet-ef` 10.0.15. The .NET 11 SDK's `dotnet new tool-manifest` creates it in `backend/` rather than `backend/.config/`; `dotnet tool restore` finds it in either place.
- `docker-compose.yml` (repository root) — PostgreSQL 17 only

### Modified

- `Domain/Transactions/MaskedPan.cs` — `FromMasked(string)` restores a stored masked value and rejects full PANs and malformed values.
- `Domain/Transactions/TransactionEvent.cs` — new leading `Sequence` parameter (1-based).
- `Domain/Transactions/Transaction.cs`:
  - the events backing field is a `List`,
  - `Events` returns a sequence-ordered snapshot,
  - private parameterless constructor for materialization.
- `Application/Transactions/CreatePurchase/CreatePurchaseHandler.cs` — the clock is truncated to microseconds (see §3.3).
- `Infrastructure/Persistence/PayFlowLabDbContext.cs` — `Transactions` set; applies configurations from the assembly.
- `Infrastructure/DependencyInjection.cs` — registers the scoped `EfTransactionRepository` instead of the singleton in-memory store.
- `Api/Program.cs` — applies migrations in Development; `app.RunAsync()`.
- `Api/Endpoints/TransactionEndpoints.cs` — the `Idempotency-Key` header is documented as required (OpenAPI operation transformer and description).
- `Application/Transactions/CreatePurchase/CreatePurchaseValidator.cs` — the idempotency key is required.
- `IntegrationTests/CustomWebApplicationFactory.cs` — Testcontainers connection string, passed through `UseSetting` (see §3.2).
- `IntegrationTests/Endpoints/TransactionEndpointsTests.cs` — new `GetTransaction_AfterRestart_IsReadFromDatabase`.
- `IntegrationTests/PayFlowLab.IntegrationTests.csproj` — adds `Testcontainers.PostgreSql` 4.17.0 (approved).
- Unit tests:
  - `MaskedPanTests`: `FromMasked` cases,
  - `TransactionTests`: event sequence,
  - `CreatePurchaseHandlerTests`: timestamp truncation,
  - handler tests now use the moved in-memory double.
- `.env.example` — `POSTGRES_*` variables for compose.
- `backend/README.md` — local database, connection string, migrations, Docker requirement for tests.

### Moved / removed

- `InMemoryTransactionRepository` moved from Infrastructure to `UnitTests/TestDoubles`. The handler unit tests still use it.
- `UnitTests/Infrastructure/InMemoryTransactionRepositoryTests.cs` was removed. The real repository is covered by the integration tests.

---

## 3. Technical Decisions and Deviations from the Plan

1. **Test host stays in `Development`, not `Testing`.**
   - Reason: the malformed-JSON test from Task 002 only covers `GlobalExceptionHandler` in Development, where minimal APIs throw `BadHttpRequestException`.
   - Side effect: every test host runs the startup auto-migration against the container, so that path is tested too. It is a no-op after the first run.
2. **The test connection string uses `UseSetting`.** `AddInfrastructure` reads the connection string while `Program.cs` registers services. Overrides from `WebApplicationFactory.ConfigureAppConfiguration` are only applied when the app is built, so they arrived too late and the API connected to `localhost:5432` from `appsettings.json`. The previous `invalid-test-host` override had the same latent problem; it went unnoticed because nothing connected to the database before this task.
3. **Timestamps are truncated to microseconds** in `CreatePurchaseHandler`. PostgreSQL `timestamptz` stores microseconds, while .NET has 100 ns ticks. Without this, the `POST` response and a later `GET` showed different timestamps. Covered by a unit test and by the strict restart comparison in the integration test.
4. **`UpdateAsync` requires a tracked aggregate** and throws for a detached one. The plan said it would attach. Attaching a detached aggregate would mark its existing event rows as modified and the new ones as unknown, which is error-prone. The only caller (the purchase handler) always updates the instance it added in the same scope.
5. **Conflict handling** on `23505` for `ux_transactions_merchant_idempotency_key`:
   - `ChangeTracker.Clear()` drops the losing aggregate, including its owned events,
   - then the winner is read back.
   - Any other database error, such as a duplicate primary key, is rethrown (tested).
6. **Fast path before insert:** with an idempotency key, the repository first looks up an existing row. The unique index is still the real guarantee under concurrency.
7. **`Money` and `AcquirerResponse` are mapped as EF complex properties.** `AcquirerResponse` uses EF 10's optional complex type support. The owned-type fallback from the plan was not needed.
8. **Cascade delete on `transaction_events`** is inherent to owned collections. Events have no meaning without their transaction, and transactions are never deleted by the application.
9. **`Idempotency-Key` is required** (decided during review; it replaces Task 002's "optional" decision).
   - **Why:** without a key, a client retry after a network timeout creates a duplicate purchase.
   - **Validation:** `CreatePurchaseValidator` reports a missing or empty key as a field error (`Idempotency-Key`), so the response is the usual `400` `ValidationProblemDetails` and the acquirer is never called.
   - **Binding:** the endpoint still binds the header as `string?`. A non-nullable parameter would make ASP.NET reject the request before validation, with a different, generic error shape.
   - **OpenAPI:** an operation transformer marks the header as `required: true` and describes it.
   - **Unchanged:** the domain and the `idempotency_key` column still allow `null`, so future transaction types (refunds, reversals) can choose their own rule.
   - **Tests:**
     - unit tests: required-key validation; handler rejects a missing key without calling the acquirer,
     - integration tests: absent and empty header return `400`; OpenAPI shows the header as required,
     - every other purchase test now sends a fresh key through a shared helper.

---

## 4. Verification

| Check | Result |
|---|---|
| `dotnet build -c Release` | Succeeded, 0 warnings, 0 errors |
| `dotnet test` — UnitTests | **132 passed**, 0 failed |
| `dotnet test` — IntegrationTests (Testcontainers `postgres:17-alpine`) | **30 passed**, 0 failed |
| `dotnet format --verify-no-changes` | Passed |
| `dotnet ef migrations script` | Reviewed. Matches the planned schema (§2 of the plan). |

Manual smoke test. It used a throwaway compose project on port 5433 with credentials passed as environment variables, and was removed afterwards with `down -v`.

- `docker compose config` was valid, and `up --wait` reported the container healthy.
- API startup in Development applied `20261130102617_InitialTransactions`.
- `POST` returned `201 Approved` with code `00`, the masked PAN, 4 events and `simulated: true`.
- After an **API restart**:
  - `GET /api/transactions/{id}` returned `200` with the same transaction,
  - a replay with the same `Idempotency-Key` returned `200` with `Idempotent-Replayed: true` and the same ID,
  - the same key with a different amount returned `409`.
- Database contents:
  - 1 row `Approved | 999999******7893 | 25.50 | EUR | 00`,
  - 4 event rows,
  - 0 rows whose JSON contains the full test PAN.
- API logs from both runs: 0 occurrences of the full test PAN.

---

## 5. Known Limitations

- **In-flight replay:** a replay while the original request is still being authorized returns the stored `Pending` state. Task 002 returned the live object instead.
- **Stuck `Pending` rows:** a transaction stays `Pending` if the process dies between insert and update (Task 014).
- **Concurrency test coverage:** the concurrent same-key test checks the result (exactly one row, one winner). It cannot force the unique-violation branch on every run, because a loser may instead hit the fast-path lookup.
- **Docker required for tests:** integration tests need a running Docker engine and fail fast with a Testcontainers error otherwise. CI `ubuntu-latest` runners provide Docker.
- **Readiness:** `GET /api/health` still does not check the database.
- **Inherited from Task 002:** the idempotency fingerprint uses the masked PAN.
- **Log noise:** on a brand-new database, EF logs one `fail` entry for the `__EFMigrationsHistory` probe before creating that table. It is expected and harmless.

---

## 6. Follow-up

- **Task 004:** listing, filtering and paging (the `ix_transactions_created_at_utc` index is already in place).
- **Task 014:** recovery or expiry of transactions left `Pending`.
- **Task 025:** add the API to `docker-compose.yml`.
- **Possible future task:** a database readiness check. It would need `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore`, a new package that requires approval.
