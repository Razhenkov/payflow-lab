
# Implementation Plan — Task 003: Transaction Persistence and Retrieval

**Task ID:** 003
**Status:** Approved (2026-11-30), implemented

---

## 1. Approach

Add an EF Core implementation of the existing `ITransactionRepository` (Application) in Infrastructure, and register it in place of the in-memory store. Handlers, endpoints and API contracts stay unchanged. The domain gets small, EF-agnostic changes so that it can be rehydrated from storage.

---

## 2. Database Schema

### `transactions`

| Column | Type | Notes |
|---|---|---|
| `id` | `uuid` PK | UUIDv7 from the domain (no DB generation) |
| `type` | `varchar(32)` | enum as string |
| `status` | `varchar(32)` | enum as string |
| `processing_outcome` | `varchar(32)` | enum as string |
| `amount` | `numeric(9,2)` | |
| `currency` | `char(3)` | ISO 4217 |
| `merchant_id` | `varchar(32)` | |
| `terminal_id` | `varchar(32)` | |
| `masked_pan` | `varchar(19)` | masked value only |
| `merchant_reference` | `varchar(64)` null | |
| `idempotency_key` | `varchar(64)` null | |
| `request_fingerprint` | `char(64)` | SHA-256 hex |
| `authorization_requested` | `boolean` | maps the private domain field |
| `acquirer_response_code` | `varchar(8)` null | |
| `acquirer_response_message` | `varchar(256)` null | |
| `acquirer_authorization_code` | `varchar(16)` null | |
| `created_at_utc` | `timestamptz` | |
| `completed_at_utc` | `timestamptz` null | |
| `xmin` | system column | concurrency token |

Indexes:
- **Unique** index `ux_transactions_merchant_idempotency_key` on `(merchant_id, idempotency_key)`, filtered `WHERE idempotency_key IS NOT NULL`.
- Index on `created_at_utc`, to prepare for Task 004 listing.

### `transaction_events`

| Column | Type | Notes |
|---|---|---|
| `transaction_id` | `uuid` FK → `transactions.id`, cascade delete | PK part 1 |
| `sequence` | `integer` | PK part 2, 1-based order |
| `type` | `varchar(48)` | enum as string |
| `occurred_at_utc` | `timestamptz` | |
| `description` | `varchar(512)` | never contains card data |

---

## 3. Domain Changes (EF-agnostic)

1. **`MaskedPan.FromMasked(string)`** — rehydrates a stored value. It validates the shape (6 digits, 3–9 `*`, 4 digits, 13–19 chars) and rejects anything that looks like a full PAN.
2. **`TransactionEvent.Sequence`** (`int`, 1-based) — an explicit order instead of relying on insertion or read order. It is assigned by `Transaction.AddEvent`. Task 013 also benefits from this.
3. **`Transaction` events backing field: array → `List<TransactionEvent>`.**
   - `Events` returns a read-only view sorted by `Sequence`.
   - Copy-on-write was only needed because the in-memory store shared aggregate instances between requests. With EF, each request has its own instance.
4. **Private parameterless constructor** on `Transaction`, so EF can materialize it. Money, the acquirer response and the events are populated by EF through backing fields.

These are additive or internal changes. Existing domain unit tests stay valid, and new tests cover `FromMasked` and event sequencing.

---

## 4. Infrastructure

- `Persistence/PayFlowLabDbContext` gets `DbSet<Transaction> Transactions` and applies configurations from its assembly.
- `Persistence/Configurations/TransactionConfiguration` (`IEntityTypeConfiguration<Transaction>`):
  - `Money` and `AcquirerResponse` as **complex properties**. EF 10 supports optional complex types, needed for `AcquirerResponse?`. If a mapping limitation appears, the fallback is owned types (same columns).
  - `MaskedPan` and `Currency` through value converters that use the domain factories.
  - Events through `OwnsMany` → `transaction_events`, keyed by `(transaction_id, sequence)`.
  - `xmin` as the concurrency token through `IsRowVersion()` on a shadow `uint` property.
- `Transactions/EfTransactionRepository` (scoped):
  - `AddOrGetExistingAsync`:
    1. Fast path: if a key is given, look up an existing transaction by `(merchant, key)`.
    2. Otherwise insert. On `DbUpdateException` caused by `PostgresException` `23505` on `ux_transactions_merchant_idempotency_key`, detach the entity and return the winner. Any other violation is rethrown.
  - `UpdateAsync` saves the tracked aggregate. It attaches the aggregate if it is detached.
  - `GetByIdAsync` uses a no-tracking read that includes the events.
- `Migrations/…_InitialTransactions` is generated with `dotnet ef migrations add`.
- `DatabaseMigrationExtensions.ApplyMigrationsAsync(IServiceProvider)` is called from `Program.cs` only when `IsDevelopment()`. This keeps `DbContext` out of the API layer.
- DI registration changes from the singleton in-memory repository to the **scoped** `EfTransactionRepository`.
- `InMemoryTransactionRepository` moves to `UnitTests/TestDoubles`, because the handler unit tests still use it. Its dedicated tests are removed; the real repository is covered by the integration tests.

---

## 5. Local Environment

- Root `docker-compose.yml`:
  - service `postgres` (`postgres:17-alpine`),
  - named volume, port `5432`, `pg_isready` healthcheck,
  - `POSTGRES_USER`, `POSTGRES_PASSWORD` and `POSTGRES_DB` required from `.env`, using the `${VAR:?}` syntax.
- `.env.example` gets the `POSTGRES_*` variables. The connection-string comment is updated to match.
- `backend/.config/dotnet-tools.json` pins `dotnet-ef` **10.0.15**. The global tool here is 9.0.8, which can't run EF 10 migrations.
- `backend/README.md` covers:
  - starting Postgres,
  - setting the connection string through env var or user-secrets,
  - migrations, and the requirement to run Docker for integration tests.

---

## 6. Testing Strategy

### Unit tests (no DB)
- `MaskedPan.FromMasked`: valid values; rejects full PANs and malformed input.
- Event `Sequence` is assigned in order.
- Existing handler tests run against the moved in-memory double.

### Integration tests (Testcontainers `postgres:17-alpine`)
- `PostgresFixture` starts one container per test collection and applies migrations once. This also proves the migration applies cleanly.
- `CustomWebApplicationFactory` uses the `Testing` environment (so no auto-migration) and the container's connection string.
- New `EfTransactionRepositoryTests`:
  - round-trip of every field, including the acquirer response and event order,
  - `null` acquirer response,
  - same-key replay,
  - **concurrent inserts with the same key → one row**,
  - a non-idempotency DB error is not swallowed.
- New `MigrationTests`: `context.Database.HasPendingModelChanges()` is `false`.
- Existing endpoint tests run unchanged against Postgres. A new test reads a created transaction back through a **fresh factory**, which proves durability across "restarts".
- A schema test checks that the `masked_pan` column is `varchar(19)` and that the full test PAN doesn't appear anywhere in the stored rows.

### CI
No workflow change is expected; GitHub `ubuntu-latest` runners provide Docker. Running the integration tests locally requires Docker Desktop.

---

## 7. Implementation Steps

1. Domain changes and unit tests.
2. DbContext, entity configuration and repository.
3. Generate the `InitialTransactions` migration and review the SQL (`dotnet ef migrations script`).
4. DI swap, Development auto-migration, and moving the in-memory store to test doubles.
5. Testcontainers fixture and integration tests.
6. docker-compose, `.env.example`, local tool manifest, README.
7. `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes`, and a manual smoke test:
   - `docker compose up`,
   - run the API,
   - POST, restart, GET.
8. `implementation-notes.md` and the task registry update.

---

## 8. Risks

| Risk | Mitigation |
|---|---|
| EF 10 optional complex type mapping for `AcquirerResponse` | Fall back to an owned type with the same columns |
| Idempotent replay of an in-flight request now returns a DB snapshot (`Pending`) instead of the live object | Document it. The response is still correct per §3.6 and the client can `GET` later. |
| Rows left `Pending` if the process dies during authorization | Out of scope; Task 014 |
| Integration tests need Docker locally | Documented. Fails fast with a clear Testcontainers error. |
