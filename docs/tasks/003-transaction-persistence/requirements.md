
# Task 003 – Transaction Persistence and Retrieval

**Task ID:** 003  
**Status:** In Review  
**Priority:** High  
**Area:** Backend / Infrastructure  
**Type:** Feature / Persistence

---

## 1. Objective

Replace the process-local in-memory transaction store from Task 002 with durable **PostgreSQL** persistence through **EF Core**, so that simulated transactions, their acquirer responses and processing events survive restarts and can be retrieved by ID.

API behaviour stays the same, with one deliberate exception added during review: the `Idempotency-Key` header becomes **required** (§3.3).

---

## 2. Approved Scope Decisions (2026-11-30)

| Topic | Decision |
|---|---|
| Branch | `feature/transactions-persistence`, from `main` (Task 002 merged in #4). |
| Integration testing | **Testcontainers** (`Testcontainers.PostgreSql`, a new test-only package) runs a real PostgreSQL instance in Docker. |
| Migrations | EF Core migrations are applied automatically at startup **in Development only**. Other environments use `dotnet ef database update` or a generated SQL script. `dotnet-ef` is pinned as a local tool. |
| Local database | Minimal root `docker-compose.yml` running **PostgreSQL only**, with credentials taken from `.env`. The full compose setup remains Task 025. |
| Idempotency key required (added 2026-11-30) | `Idempotency-Key` is **required** on `POST /api/transactions/purchases`. Without it, a client retry after a network timeout creates a duplicate purchase. This replaces the "optional" decision from Task 002. The `idempotency_key` column stays nullable, so future transaction types (refunds, reversals) can decide independently. |

---

## 3. Functional Requirements

### 3.1 Persist transactions

- `POST /api/transactions/purchases` persists the transaction to PostgreSQL:
  - insert as `Pending` before authorization,
  - update with the final status, processing outcome and acquirer response after authorization.
- Persisted data:
  - all transaction fields,
  - the masked PAN only,
  - the acquirer response, when present,
  - the ordered processing events.
- No full PAN, CVV/CVC, expiry date, PIN or track data is ever written to the database.

### 3.2 Retrieve transactions

- `GET /api/transactions/{id}` reads from PostgreSQL. It returns the same contract as Task 002, including the events in their original order, or `404`.
- Data survives an API restart.
- Listing, filtering and paging remain out of scope (Task 004).

### 3.3 Idempotency in the database

- The idempotency rules from Task 002 §3.6 still apply, except that the key is now **required**:
  - a missing or empty `Idempotency-Key` returns `400` `ValidationProblemDetails`, and the acquirer is not contacted,
  - OpenAPI documents the header as required.
- Uniqueness of `(merchantId, idempotencyKey)` is enforced by a **unique database index**, so concurrent requests across processes create at most one transaction.
- A unique-index violation on insert is handled as a replay or a conflict, never as a `500`.

### 3.4 Schema management

- The schema is created through an EF Core migration (`InitialTransactions`).
- The EF model must have no changes that are missing from the migrations. A test checks this.
- In Development, pending migrations are applied at startup.

---

## 4. Technical Constraints

- Follow the root and backend `CLAUDE.md`:
  - The Domain stays free of EF Core. Mapping lives in Infrastructure through the Fluent API, with no data annotations on domain types.
  - Endpoints never access `DbContext`.
- Use `decimal` amounts mapped to `numeric(9,2)`, ISO 4217 currency codes, and UTC `timestamptz` columns.
- Enums are stored as readable strings.
- Table and column names use `snake_case`. Names are mapped explicitly, with no naming-convention package.
- Optimistic concurrency uses the PostgreSQL `xmin` system column.
- New packages: only `Testcontainers.PostgreSql` (tests) and the `dotnet-ef` local tool. Everything else is already referenced.

---

## 5. Out of Scope

- Transaction listing, filtering and paging (Task 004)
- Merchant, terminal and card tables (Tasks 005–007)
- Event history as a separate queryable feature (Task 013)
- Recovering transactions left `Pending` after a crash (Task 014)
- Database health/readiness checks
- Containerizing the API or frontend (Task 025)

---

## 6. Acceptance Criteria

- [ ] Transactions, acquirer responses and ordered events are stored in PostgreSQL and survive an API restart.
- [ ] `GET /api/transactions/{id}` returns persisted transactions with the Task 002 contract, or `404`.
- [ ] A unique index on `(merchant_id, idempotency_key)` exists. Concurrent requests with the same key create exactly one row (integration-tested).
- [ ] Idempotent replay and `409` conflict behaviour is unchanged (integration-tested against PostgreSQL).
- [ ] A purchase without an `Idempotency-Key` (absent or empty) returns `400`, and OpenAPI marks the header as required.
- [ ] Only the masked PAN is stored. No column can hold a full PAN.
- [ ] The `InitialTransactions` migration exists, and a test proves the model has no pending changes.
- [ ] Migrations are applied automatically in Development only.
- [ ] `docker compose up -d` starts a local PostgreSQL using credentials from `.env`. No secrets are committed.
- [ ] `dotnet build`, `dotnet test` and `dotnet format --verify-no-changes` pass.
