
# Implementation Notes — Task 002: Basic Purchase Transaction Workflow

**Task ID:** 002
**Status:** In Review
**Implemented:** 2026-11-29

---

## 1. Summary

Implemented the first end-to-end **simulated** purchase workflow, as planned in `implementation-plan.md`. A purchase is:

1. validated,
2. created as `Pending`,
3. authorized through the `IAcquirerGateway` abstraction against `BasicAcquirerSimulator`,
4. finished as `Approved`, `Declined`, `TimedOut` or `Failed`,
5. stored in a thread-safe in-memory repository.

Business status, technical processing outcome and acquirer response are kept separate. Only the masked PAN is stored, returned or sent to the acquirer. An optional `Idempotency-Key` header protects against duplicates.

---

## 2. Files

### Created

**Domain**
- `src/PayFlowLab.Domain/Common/DomainException.cs`
- `src/PayFlowLab.Domain/Transactions/` — `Transaction.cs`, `TransactionType.cs`, `TransactionStatus.cs`, `ProcessingOutcome.cs`, `TransactionEvent.cs`, `TransactionEventType.cs`, `Money.cs`, `Currency.cs`, `MaskedPan.cs`, `AcquirerResponse.cs`, `InvalidTransactionStateException.cs`

**Application**
- `src/PayFlowLab.Application/Common/` — `Error.cs`, `Result.cs`
- `src/PayFlowLab.Application/Transactions/` — `TransactionDto.cs`, `TransactionProcessingOptions.cs`, `CardNumberRules.cs`
- `src/PayFlowLab.Application/Transactions/Abstractions/` — `IAcquirerGateway.cs` (also contains `AuthorizationRequest`, `AuthorizationResponse`, `AcquirerCommunicationException`), `ITransactionRepository.cs`
- `src/PayFlowLab.Application/Transactions/CreatePurchase/` — `CreatePurchaseCommand.cs`, `CreatePurchaseValidator.cs`, `CreatePurchaseHandler.cs`, `CreatePurchaseResult.cs`
- `src/PayFlowLab.Application/Transactions/GetTransactionById/GetTransactionByIdHandler.cs`

**Infrastructure**
- `src/PayFlowLab.Infrastructure/Transactions/InMemoryTransactionRepository.cs`
- `src/PayFlowLab.Infrastructure/AcquirerSimulator/` — `BasicAcquirerSimulator.cs`, `AcquirerSimulatorOptions.cs`

**API**
- `src/PayFlowLab.Api/Endpoints/TransactionEndpoints.cs`
- `src/PayFlowLab.Api/Endpoints/Contracts/CreatePurchaseRequest.cs`
- `src/PayFlowLab.Api/Extensions/ErrorResultExtensions.cs`
- `src/PayFlowLab.Api/Extensions/OptionsRegistrationExtensions.cs`

**Tests**
- `tests/PayFlowLab.UnitTests/TestData.cs`
- `tests/PayFlowLab.UnitTests/TestDoubles/` — `FakeTimeProvider.cs`, `FakeAcquirerGateway.cs`
- `tests/PayFlowLab.UnitTests/Domain/Transactions/` — `MoneyTests.cs`, `MaskedPanTests.cs`, `TransactionTests.cs`
- `tests/PayFlowLab.UnitTests/Application/Transactions/` — `CardNumberRulesTests.cs`, `CreatePurchaseValidatorTests.cs`, `CreatePurchaseHandlerTests.cs`, `GetTransactionByIdHandlerTests.cs`
- `tests/PayFlowLab.UnitTests/Infrastructure/` — `InMemoryTransactionRepositoryTests.cs`, `BasicAcquirerSimulatorTests.cs`
- `tests/PayFlowLab.IntegrationTests/Endpoints/TransactionEndpointsTests.cs`
- `tests/PayFlowLab.IntegrationTests/StartupConfigurationTests.cs`

### Modified

- `src/PayFlowLab.Application/DependencyInjection.cs`: registers the handlers, the validator and `TimeProvider.System`.
- `src/PayFlowLab.Infrastructure/DependencyInjection.cs`: registers the in-memory repository and the simulator.
- `src/PayFlowLab.Api/Program.cs`: binds and validates options, converts enums to strings in JSON, maps the transaction endpoints.
- `src/PayFlowLab.Api/appsettings.json`: adds the `TransactionProcessing` and `AcquirerSimulator` sections.
- `src/PayFlowLab.Api/Middleware/GlobalExceptionHandler.cs`: maps `BadHttpRequestException` to 400 (see §3.5).
- `tests/PayFlowLab.UnitTests/PayFlowLab.UnitTests.csproj`: adds the Infrastructure reference (approved) and bumps `Microsoft.Extensions.DependencyInjection` from 10.0.0 to 10.0.15 to resolve a NU1605 downgrade error that the new reference introduced.
- `tests/PayFlowLab.IntegrationTests/CustomWebApplicationFactory.cs`: adds an `AdditionalSettings` hook and `DecliningWebApplicationFactory`.
- `backend/README.md`: documents the endpoints, configuration and test cards.

No new NuGet packages. No database changes.

---

## 3. Technical Decisions and Deviations from the Plan

1. **Options binding lives in the API.** The Application project only references `Microsoft.Extensions.DependencyInjection.Abstractions`, so it cannot use `IOptions<T>` without a new package. Application and Infrastructure therefore depend on plain options classes. `AddValidatedOptions<T>` in the API binds them from configuration, validates them at startup (`ValidateOnStart`, with detailed messages) and registers the bound instance.
2. **`SimulatorBinPrefixes` has no built-in default.** The configuration binder appends to arrays, so a code default could never be removed. The default (`999999`) lives in `appsettings.json`, and startup fails if the list is empty.
3. **Unexpected gateway exceptions are rethrown.** The plan said to mark the transaction Failed. It is still marked Failed and saved, but the exception is then rethrown so the global handler logs it and returns a 500. This was needed because the Application layer has no logger (no `Logging.Abstractions` package), and silently converting a bug into a business outcome would hide it. Expected transport failures (`AcquirerCommunicationException`) return `201` with status `Failed`, as planned.
4. **The timeout holds even if a gateway ignores cancellation.** The gateway call is wrapped in `WaitAsync(linkedToken)`, so a misbehaving gateway cannot block past the configured timeout. This is covered by a test.
5. **Malformed JSON returned 500 (bug carried over from Task 001).** In Development, minimal APIs throw `BadHttpRequestException` for unreadable input, and `GlobalExceptionHandler` turned every exception into a 500. It now returns the exception's own status code (400) with a generic message. Exception details are left out because they may contain fragments of the request body. Found during the manual smoke test and covered by a test.
6. **Idempotency keys use visible ASCII only** (0x21–0x7E, no spaces), which is slightly stricter than "printable ASCII" in the requirements.
7. **Domain hardening beyond the plan:**
   - `ApplyAcquirerResponse` and `MarkTimedOut` require that authorization was requested first.
   - The events list is copy-on-write, so concurrent readers (e.g. an idempotent replay while the original is still processing) always see a stable snapshot.
   - Transaction IDs are UUIDv7, so they sort by time.
8. **Card-number redaction:** `CreatePurchaseCommand` and `CreatePurchaseRequest` override `ToString()` so the card number cannot reach logs through the compiler-generated record `ToString()`.

---

## 4. Verification

| Check | Result |
|---|---|
| `dotnet build --no-incremental` | Succeeded, 0 warnings, 0 errors |
| `dotnet test` — UnitTests | **120 passed**, 0 failed |
| `dotnet test` — IntegrationTests | **14 passed**, 0 failed |

Manual smoke test against the running API (Development, `AcquirerSimulator__DeclineAboveAmount=100`):

- POST approve: `201` with a `Location` header, `Approved`, code `00`, masked PAN, 4 events, `simulated: true`.
- Replay with the same `Idempotency-Key`: `200` with `Idempotent-Replayed: true`.
- POST 150.00: `Declined`, code `51`.
- Card `4111111111111111` (outside the simulator range): `400` with a `cardNumber` error, card not echoed.
- Malformed JSON: returned `500`. Fixed (§3.5) and now covered by an integration test that expects `400`. The server was not restarted to repeat this one call manually.
- `/openapi/v1.json` lists both transaction routes, with enums as strings. `/scalar/v1` returns `200`.
- Server log: searched for both test card numbers, 0 occurrences.

---

## 5. Known Limitations

- Transactions are in memory and per process; they are lost on restart (Task 003).
- The in-memory repository stores aggregates by reference.
- The idempotency fingerprint uses the masked PAN, so two different test cards with the same first-6/last-4 digits are treated as the same payload.
- The simulator supports only approve and decline-above-amount. Delays, timeouts, communication errors and response-code scenarios are exercised only through the fake gateway in unit tests (Tasks 008/009).
- `merchantId` and `terminalId` are not checked against real entities (Tasks 005/006).

---

## 6. Follow-up

- **Task 003:**
  - Map `Transaction` with the EF Core Fluent API. This needs a private parameterless constructor or field mapping, and a way to rehydrate `MaskedPan` from its stored value.
  - Implement `ITransactionRepository` with a unique index on `(MerchantId, IdempotencyKey)`.
  - Add the first migration.
