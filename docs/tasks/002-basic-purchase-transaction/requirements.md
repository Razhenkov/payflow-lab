
# Task 002 – Basic Purchase Transaction Workflow

**Task ID:** 002  
**Status:** Completed  
**Priority:** High  
**Area:** Backend  
**Type:** Feature / Transaction Engine

---

## 1. Objective

Implement the first end-to-end **simulated** purchase transaction workflow:

1. A client submits a purchase request through the API.
2. The backend validates it.
3. A transaction is created with `Pending` status.
4. The transaction engine sends a simulated authorization request through an acquirer abstraction.
5. A minimal acquirer simulator returns a response.
6. The transaction status, technical processing outcome, acquirer response and processing events are recorded.
7. The API returns the result.

A simulated approval does not mean money has moved. No real payment network is ever contacted.

---

## 2. Approved Scope Decisions (2026-11-29)

| Topic | Decision |
|---|---|
| Persistence | Thread-safe **in-memory** `ITransactionRepository`. EF Core / PostgreSQL persistence is Task 003. |
| Card input | Accept a **simulated test PAN** only if it passes the Luhn check **and** starts with a configured simulator-only BIN prefix. Only the **masked PAN** is stored, returned or logged. No CVV/CVC, expiry, PIN or track data is accepted. |
| Merchant / terminal | `merchantId` and `terminalId` are **free-text identifiers** (format and length validation only). Real entities and existence checks come in Tasks 005/006. |
| Idempotency | Optional `Idempotency-Key` header, scoped per merchant, is **in scope**. |

---

## 3. Functional Requirements

### 3.1 Create purchase

- `POST /api/transactions/purchases`
- Request fields:
  - `merchantId` (required)
  - `terminalId` (required)
  - `amount` (required)
  - `currency` (required)
  - `cardNumber` (required, simulated test PAN only)
  - `merchantReference` (optional)
- Optional header: `Idempotency-Key`.
- The transaction is created with type `Purchase` and status `Pending`. It is then authorized through the acquirer abstraction, ending in one of:
  - `Approved`
  - `Declined`
  - `Failed` (communication error)
  - `TimedOut` (acquirer did not respond within the configured timeout)
- A business decline is a successful API call: the response is `201 Created` with status `Declined`.

### 3.2 Get transaction by ID

- `GET /api/transactions/{id}` returns the transaction, or `404 Not Found`.
- Listing, filtering and paging are out of scope (Tasks 003/004).

### 3.3 Status, outcome and acquirer response are distinct

Every transaction exposes three separate concepts:

| Concept | Values (this task) |
|---|---|
| Business status | `Pending`, `Approved`, `Declined`, `Failed`, `TimedOut` |
| Technical processing outcome | `NotProcessed`, `Completed`, `CommunicationError`, `Timeout` |
| Acquirer response | response code, response message, authorization code (present only when the acquirer responded) |

### 3.4 Status transitions

| From | Allowed to |
|---|---|
| `Pending` | `Approved`, `Declined`, `Failed`, `TimedOut` |
| `Approved`, `Declined`, `Failed`, `TimedOut` | *(none in this task — refunds and reversals come later)* |

Any other transition is rejected by the domain model.

### 3.5 Processing events

The transaction records ordered, UTC-timestamped events:

- `TransactionCreated`
- `AuthorizationRequested`
- `AcquirerResponseReceived` (only when the acquirer responded)
- One terminal event: `TransactionApproved`, `TransactionDeclined`, `TransactionFailed` or `TransactionTimedOut`

Events are returned in the transaction details response. Persisting them as a separate history is Task 013.

### 3.6 Idempotency

- `Idempotency-Key`: optional, 1–64 printable ASCII characters, unique per `merchantId`.
- **Same key, same payload:** returns the original transaction (`200 OK`, header `Idempotent-Replayed: true`). The request is not reprocessed.
- **Same key, different payload:** returns `409 Conflict`.
- Concurrent requests with the same key must create at most one transaction.

### 3.7 Minimal acquirer simulator

A deliberately small stand-in until Task 008:

- Approves by default (response code `00`, with an authorization code).
- Declines with code `51` ("Insufficient funds (simulated)") when the amount is above a configurable threshold (disabled by default).
- Behaviour is configured through application configuration, never hardcoded in endpoints.

---

## 4. Validation Rules

| Field | Rule |
|---|---|
| `merchantId` | Required, 1–36 chars (fits a GUID), letters, digits, `-`, `_` |
| `terminalId` | Required, 1–36 chars (fits a GUID), letters, digits, `-`, `_` |
| `amount` | Required, > 0, ≤ 999,999.99, at most 2 decimal places |
| `currency` | Required, ISO 4217 alphabetic code from the supported set: `EUR`, `USD`, `GBP` |
| `cardNumber` | Required, 13–19 digits, Luhn-valid, starts with a configured simulator BIN prefix |
| `merchantReference` | Optional, ≤ 64 chars |
| `Idempotency-Key` | Optional, 1–64 printable ASCII chars |

Validation failures return `400` with RFC 7807 `ValidationProblemDetails`. Error messages never echo the card number.

---

## 5. Safety Requirements

- Never store, return or log the full card number. Use the masked form only: first 6 + last 4 digits (e.g. `999999******1234`).
- Reject PANs outside the simulator BIN prefixes, so real card numbers are never accepted.
- All transaction responses include `"simulated": true`.
- No real payment network or external service is contacted.

---

## 6. Technical Constraints

- Follow root and backend `CLAUDE.md`: Minimal APIs, thin endpoints, business logic in Domain/Application, no DbContext access from endpoints.
- The Domain stays free of ASP.NET Core and EF Core.
- Use `decimal` for amounts and explicit ISO 4217 currency codes.
- Use UTC timestamps via `TimeProvider`.
- No new NuGet packages.

---

## 7. Out of Scope

- EF Core entities, migrations and PostgreSQL persistence (Task 003)
- Transaction listing, filtering and paging (Tasks 003/004)
- Merchant, terminal and card entities (Tasks 005–007)
- Configurable acquirer profiles and scenarios, delays, magic amounts (Tasks 008/009)
- Authorization/capture, refunds, reversals (Tasks 010–012)
- Frontend

---

## 8. Acceptance Criteria

- [ ] `POST /api/transactions/purchases` creates and processes a simulated purchase and returns `201` with status, processing outcome, acquirer response, masked PAN, events and `simulated: true`.
- [ ] Amounts above the configured decline threshold return status `Declined` with response code `51`.
- [ ] An acquirer timeout produces `TimedOut` with outcome `Timeout`; a communication error produces `Failed` with outcome `CommunicationError` (verified by tests).
- [ ] Invalid input returns `400` `ValidationProblemDetails` without echoing the card number.
- [ ] A non-simulator or Luhn-invalid PAN is rejected.
- [ ] `GET /api/transactions/{id}` returns the transaction or `404`.
- [ ] Idempotent replay returns the original transaction; a conflicting payload returns `409`.
- [ ] Illegal status transitions are rejected by the domain model (unit-tested).
- [ ] The full PAN is never present in responses, stored state or logs.
- [ ] Endpoints are documented in OpenAPI.
- [ ] `dotnet build` and `dotnet test` pass.
