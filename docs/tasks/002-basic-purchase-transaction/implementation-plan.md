
# Implementation Plan — Task 002: Basic Purchase Transaction Workflow

**Task ID:** 002
**Status:** Implemented — see `implementation-notes.md` for what was built and verified.
**Based on:** `requirements.md` (this directory), root `CLAUDE.md`, `backend/CLAUDE.md`, and Task 001 as built.

---

## 1. Overview

Add the first transaction slice across all four layers:

- **Domain:** `Transaction` aggregate with guarded status transitions, value objects and events.
- **Application:** `CreatePurchase` and `GetTransactionById` use cases, plus the `IAcquirerGateway` and `ITransactionRepository` abstractions.
- **Infrastructure:** an in-memory repository and a minimal `BasicAcquirerSimulator`.
- **API:** `TransactionEndpoints` under `/api/transactions`.

No new NuGet packages. No database changes (persistence is Task 003).

---

## 2. Files

```text
backend/src/
├── PayFlowLab.Domain/
│   ├── Common/
│   │   └── DomainException.cs
│   └── Transactions/
│       ├── Transaction.cs                 (aggregate root)
│       ├── TransactionType.cs             (Purchase)
│       ├── TransactionStatus.cs           (Pending, Approved, Declined, Failed, TimedOut)
│       ├── ProcessingOutcome.cs           (NotProcessed, Completed, CommunicationError, Timeout)
│       ├── TransactionEvent.cs            (record: Type, OccurredAtUtc, Description)
│       ├── TransactionEventType.cs
│       ├── Money.cs                       (value object)
│       ├── Currency.cs                    (value object, supported ISO 4217 set)
│       ├── MaskedPan.cs                   (value object, first6 + last4)
│       ├── AcquirerResponse.cs            (value object: ResponseCode, Message, AuthorizationCode?)
│       └── InvalidTransactionStateException.cs
│
├── PayFlowLab.Application/
│   ├── Common/
│   │   ├── Result.cs                      (Result<T> + Error)
│   │   ├── Error.cs                       (Code, Message, ErrorType: Validation/NotFound/Conflict)
│   │   └── ValidationErrors.cs            (field → messages)
│   ├── Transactions/
│   │   ├── Abstractions/
│   │   │   ├── IAcquirerGateway.cs
│   │   │   ├── AuthorizationRequest.cs
│   │   │   ├── AuthorizationResponse.cs
│   │   │   ├── AcquirerCommunicationException.cs
│   │   │   └── ITransactionRepository.cs
│   │   ├── CreatePurchase/
│   │   │   ├── CreatePurchaseCommand.cs
│   │   │   ├── CreatePurchaseValidator.cs
│   │   │   ├── CreatePurchaseHandler.cs   (ICreatePurchaseHandler + impl)
│   │   │   └── CreatePurchaseResult.cs    (Transaction DTO + WasReplayed flag)
│   │   ├── GetTransactionById/
│   │   │   └── GetTransactionByIdHandler.cs
│   │   ├── TransactionDto.cs              (+ mapping from aggregate)
│   │   ├── CardNumberRules.cs             (Luhn + BIN prefix check, masking)
│   │   └── TransactionProcessingOptions.cs (AcquirerTimeout, SimulatorBinPrefixes)
│   └── DependencyInjection.cs             (modified)
│
├── PayFlowLab.Infrastructure/
│   ├── Transactions/
│   │   └── InMemoryTransactionRepository.cs
│   ├── AcquirerSimulator/
│   │   ├── BasicAcquirerSimulator.cs      (IAcquirerGateway)
│   │   └── AcquirerSimulatorOptions.cs    (DeclineAboveAmount?)
│   └── DependencyInjection.cs             (modified)
│
└── PayFlowLab.Api/
    ├── Endpoints/
    │   ├── TransactionEndpoints.cs
    │   └── Contracts/
    │       └── CreatePurchaseRequest.cs
    ├── Extensions/
    │   └── ResultExtensions.cs            (Error → ProblemDetails / ValidationProblem)
    ├── Program.cs                         (modified: MapTransactionEndpoints, TimeProvider)
    └── appsettings.json                   (modified: TransactionProcessing + AcquirerSimulator sections)
```

---

## 3. Domain Design

### 3.1 `Transaction`

```csharp
public sealed class Transaction
{
    public Guid Id { get; }
    public TransactionType Type { get; }               // Purchase
    public TransactionStatus Status { get; private set; }
    public ProcessingOutcome ProcessingOutcome { get; private set; }
    public Money Amount { get; }
    public string MerchantId { get; }
    public string TerminalId { get; }
    public MaskedPan MaskedPan { get; }
    public string? MerchantReference { get; }
    public string? IdempotencyKey { get; }
    public string RequestFingerprint { get; }
    public AcquirerResponse? AcquirerResponse { get; private set; }
    public DateTime CreatedAtUtc { get; }
    public DateTime? CompletedAtUtc { get; private set; }
    public IReadOnlyList<TransactionEvent> Events { get; }

    public static Transaction CreatePurchase(..., DateTime nowUtc);  // Pending + TransactionCreated
    public void MarkAuthorizationRequested(DateTime nowUtc);         // event only; requires Pending
    public void ApplyAcquirerResponse(AcquirerResponse response, bool approved, DateTime nowUtc);
                                                                     // → Approved | Declined, outcome Completed
    public void MarkTimedOut(DateTime nowUtc);                       // → TimedOut, outcome Timeout
    public void MarkFailed(string reason, DateTime nowUtc);          // → Failed, outcome CommunicationError
}
```

- All state changes go through a private `TransitionTo(TransactionStatus target)` that checks the allowed-transition table (requirements §3.4). An illegal transition throws `InvalidTransactionStateException`.
- Time is passed in as `DateTime nowUtc`, so the Domain does not depend on a clock. Non-UTC values are rejected.
- No EF Core attributes. Task 003 maps the aggregate with Fluent API and may add a private parameterless constructor at that point.

### 3.2 Value objects

- **`Money(decimal Amount, Currency Currency)`:** amount > 0, at most 2 decimal places, at most 999,999.99.
- **`Currency`:** `Create(string code)` normalises to uppercase and validates against `{ EUR, USD, GBP }`.
- **`MaskedPan`:** built only from a validated PAN, keeping first 6 + last 4. `ToString()` returns the masked form. The full PAN is never kept as a field.
- **`AcquirerResponse(string ResponseCode, string Message, string? AuthorizationCode)`**.

---

## 4. Application Design

### 4.1 Abstractions

```csharp
public interface IAcquirerGateway
{
    Task<AuthorizationResponse> AuthorizeAsync(AuthorizationRequest request, CancellationToken ct);
}

public sealed record AuthorizationRequest(
    Guid TransactionId, string MerchantId, string TerminalId,
    decimal Amount, string Currency, string MaskedPan);  // the full PAN never crosses this boundary

public sealed record AuthorizationResponse(
    bool Approved, string ResponseCode, string Message, string? AuthorizationCode);

// Thrown by gateway implementations for transport-level failures.
public sealed class AcquirerCommunicationException : Exception { ... }

public interface ITransactionRepository
{
    // Atomically adds; returns the existing transaction if (merchantId, idempotencyKey) is already taken.
    Task<Transaction?> AddOrGetExistingAsync(Transaction transaction, CancellationToken ct);
    Task UpdateAsync(Transaction transaction, CancellationToken ct);
    Task<Transaction?> GetByIdAsync(Guid id, CancellationToken ct);
}
```

`AddOrGetExistingAsync` makes the idempotency check race-free. Task 003 implements the same contract with a unique index on `(MerchantId, IdempotencyKey)`.

### 4.2 `CreatePurchaseHandler` flow

1. **Validate:** `CreatePurchaseValidator` checks the field rules from requirements §4 and returns `Error.Validation` with field errors. `CardNumberRules` does the Luhn and BIN-prefix checks against `TransactionProcessingOptions.SimulatorBinPrefixes`.
2. **Create:** build `Money`, `MaskedPan` and the request fingerprint (SHA-256 of the normalised terminalId, amount, currency, masked PAN and merchantReference), then call `Transaction.CreatePurchase(...)`. The transaction is Pending.
3. **Idempotency check:** call `repository.AddOrGetExistingAsync(transaction)`.
   - If it returns an existing transaction with the same fingerprint, return it with `WasReplayed = true`.
   - If the fingerprint differs, return `Error.Conflict`.
4. **Authorize:**
   - Call `transaction.MarkAuthorizationRequested(now)`.
   - Call `gateway.AuthorizeAsync` with a linked `CancellationTokenSource` that is cancelled after `AcquirerTimeout` (default 10 s, created via `TimeProvider` so tests control it).
5. **Apply the result:**
   - A response arrives: `ApplyAcquirerResponse` sets Approved or Declined.
   - The timeout fires (and the caller has not cancelled): `MarkTimedOut`.
   - `AcquirerCommunicationException`, or any other gateway exception (logged without card data): `MarkFailed`.
   - The caller's own token is cancelled: still mark the transaction `Failed` ("Processing cancelled"), so it never stays Pending, then rethrow `OperationCanceledException`.
6. **Save and return:** call `repository.UpdateAsync` and return the `TransactionDto`.

### 4.3 `Result` and errors

`Result<T>` holds either a value or an `Error(Code, Message, ErrorType, IReadOnlyDictionary<string,string[]>? FieldErrors)`. The handlers never throw for expected failures. Domain exceptions only signal programming errors and are mapped to 500 by the existing `GlobalExceptionHandler`.

### 4.4 `TransactionDto`

```json
{
  "id": "…",
  "type": "Purchase",
  "status": "Approved",
  "processingOutcome": "Completed",
  "amount": 25.50,
  "currency": "EUR",
  "merchantId": "MERCH-001",
  "terminalId": "TERM-0001",
  "maskedPan": "999999******1234",
  "merchantReference": "ORDER-123",
  "acquirerResponse": { "responseCode": "00", "message": "Approved (simulated)", "authorizationCode": "A1B2C3" },
  "createdAtUtc": "…",
  "completedAtUtc": "…",
  "events": [ { "type": "TransactionCreated", "occurredAtUtc": "…", "description": "…" } ],
  "simulated": true
}
```

Enums are serialized as strings.

---

## 5. Infrastructure Design

- **`InMemoryTransactionRepository`:** singleton. It keeps a `ConcurrentDictionary<Guid, Transaction>` plus a `ConcurrentDictionary<(string MerchantId, string Key), Guid>` idempotency index. `AddOrGetExistingAsync` uses `TryAdd` on the index first, which makes it atomic.
  - Known limitation: aggregates are stored by reference. This is acceptable for the in-memory stand-in and goes away in Task 003.
- **`BasicAcquirerSimulator`:** reads `AcquirerSimulator:DeclineAboveAmount` (a nullable decimal; null means always approve) via `IOptions`.
  - Approval: `00`, "Approved (simulated)", and a 6-character authorization code derived deterministically from the transaction ID.
  - Decline: `51`, "Insufficient funds (simulated)".
  - It makes no network calls and adds no delay.
- **DI:** `AddInfrastructure` registers the repository (singleton) and the simulator (`IAcquirerGateway`, singleton) and binds the options.

---

## 6. API Design

| Method & route | Success | Errors |
|---|---|---|
| `POST /api/transactions/purchases` | `201 Created` + `Location: /api/transactions/{id}` (also used for declines, timeouts and failures). An idempotent replay returns `200 OK` with `Idempotent-Replayed: true` | `400` ValidationProblem, `409` Problem |
| `GET /api/transactions/{id:guid}` | `200 OK` | `404` Problem |

- The handlers bind the request plus `[FromHeader(Name = "Idempotency-Key")]`, call the use case and map the result through `ResultExtensions`. No logic beyond that.
- `.WithName`, `.WithDescription`, `.Produces<…>` and `.ProducesValidationProblem` provide the OpenAPI metadata. The description states that processing is simulated.
- `Program.cs` registers `TimeProvider.System` as a singleton and calls `app.MapTransactionEndpoints()`.
- Configuration added to `appsettings.json`:

```json
"TransactionProcessing": { "AcquirerTimeoutSeconds": 10, "SimulatorBinPrefixes": [ "999999" ] },
"AcquirerSimulator": { "DeclineAboveAmount": null }
```

`999999` is a fictional prefix in the ISO "national use" range. It is configurable but never a real issuer BIN.

---

## 7. Testing Strategy

All tests are deterministic, with no network access and no database.

**Unit tests (`PayFlowLab.UnitTests`)**

- `Domain/Transactions/MoneyTests`: positive amounts, 2-decimal limit, maximum amount, currency validation and normalisation.
- `Domain/Transactions/MaskedPanTests`: masking format, lengths 13–19.
- `Domain/Transactions/TransactionTests`:
  - creation is Pending with a `TransactionCreated` event
  - each allowed transition sets the correct status, outcome and events
  - every illegal transition (e.g. Approved → Declined, a second response) throws
  - non-UTC time is rejected
- `Application/Transactions/CardNumberRulesTests`: Luhn valid/invalid, BIN allowlist, non-digits.
- `Application/Transactions/CreatePurchaseValidatorTests`: each rule from requirements §4; error messages never contain the PAN.
- `Application/Transactions/CreatePurchaseHandlerTests`, using a hand-written fake gateway, the in-memory repo and a small hand-written `FakeTimeProvider` in the test project (no new package):
  - approve, decline
  - timeout → TimedOut/Timeout
  - communication exception → Failed/CommunicationError
  - caller cancellation → Failed and rethrown
  - idempotent replay (gateway called once), idempotency conflict
- `Infrastructure` (the UnitTests project gets a reference to Infrastructure):
  - `InMemoryTransactionRepositoryTests`: concurrent `AddOrGetExistingAsync` with the same key creates exactly one transaction.
  - `BasicAcquirerSimulatorTests`: default approve, decline above threshold, deterministic auth code.

**Integration tests (`PayFlowLab.IntegrationTests`)**

- `Endpoints/TransactionEndpointsTests`:
  - POST approve → 201, Location header, masked PAN, `simulated: true`, and the response body does not contain the full PAN
  - POST decline: the factory sets `AcquirerSimulator:DeclineAboveAmount`; expect 201 with `Declined`/`51`
  - POST invalid → 400 ValidationProblem
  - POST non-simulator PAN → 400
  - idempotent replay → 200 with header; conflict → 409
  - GET by ID → 200; unknown ID → 404

---

## 8. Implementation Steps

1. Domain: value objects, enums, events, `Transaction` and exceptions, plus their unit tests.
2. Application: `Result`/`Error`, abstractions, options, `CardNumberRules`, validator, handlers, DTO mapping, DI, plus their unit tests.
3. Infrastructure: in-memory repository, simulator, options, DI, plus their unit tests.
4. API: request contract, `ResultExtensions`, `TransactionEndpoints`, `Program.cs` and configuration, plus integration tests.
5. Run `dotnet build` and `dotnet test`, and fix anything introduced.
6. Manually smoke-test via Scalar (`/scalar/v1`): approve, decline, 400, replay.
7. Write `implementation-notes.md` and set the Task 002 status in `docs/tasks/README.md`.

Each step is built and tested before moving to the next.

---

## 9. Risks and Considerations

1. **Unit test project referencing Infrastructure.** Task 001 set UnitTests → Application and Domain. Adding Infrastructure lets the simulator and repository be unit-tested without the API host. The alternative is to cover them only through integration tests.
2. **Idempotency fingerprint uses the masked PAN.** Two different test PANs with the same first-6/last-4 digits look identical. This is acceptable for a simulator and avoids keeping any full-PAN derivative.
3. **The in-memory store is per process and lost on restart.** This is intended until Task 003.
4. **Timeouts use `TimeProvider`-based cancellation.** `CancellationTokenSource(TimeSpan, TimeProvider)` keeps timeout tests instant and deterministic.
5. **`201` for declined, failed and timed-out transactions.** This is intentional: the resource was created, and the business outcome is in the body. Clients must read `status`, not just the HTTP code.
