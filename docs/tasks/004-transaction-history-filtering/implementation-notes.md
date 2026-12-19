
# Implementation Notes — Task 004: Transaction History and Filtering

**Task ID:** 004
**Status:** Completed
**Implemented:** 2026-12-18
**Branch:** `feature/transaction-history` (from `main` after #6)

---

## 1. Summary

`GET /api/transactions` returns a cursor-paged, filterable, sortable list of simulated transactions as lightweight summaries (no processing events).

- **Cursor (keyset) paging:** `pageSize` (default 20, max 100) and an opaque `cursor`. The response has `items`, `pageSize`, `nextCursor` and `hasMore`. Forward only, no total count.
- **Filters:** merchant, terminal, one or more statuses, type, processing outcome, currency, merchant reference, created-at range (from inclusive, to exclusive) and amount range (inclusive).
- **Sorting:** by `createdAt` (default, newest first) or `amount`, always with the ID as tie-breaker.
- **Errors:** invalid parameters, malformed cursors, and cursors used with a different sort return `400` `ValidationProblemDetails` keyed by parameter name.
- **Query:** one SQL statement (filters + keyset condition + `ORDER BY` + `LIMIT pageSize + 1`). No `COUNT`; `transaction_events` is never read.
- **Index:** new `ix_transactions_merchant_id_created_at_utc_id` (migration `AddTransactionListIndexes`).

No domain changes and no new packages.

The task was first implemented with offset paging (as approved), then switched to cursor paging at the developer's request on the same day, before anything was committed. See plan §0.

---

## 2. Files

### Created

**Application**
- `Common/CursorPage.cs` — `Items`, `PageSize`, `NextCursor`, computed `HasMore`; reusable by later list endpoints.
- `Transactions/TransactionSummaryDto.cs` — list item; `Simulated` is always `true`.
- `Transactions/IdentifierRules.cs` — the merchant/terminal ID rule (1–36 chars, `[A-Za-z0-9_-]`), shared by both validators.
- `Transactions/ListTransactions/ListTransactionsQuery.cs` — raw string input.
- `Transactions/ListTransactions/TransactionListCriteria.cs` — validated criteria, plus `TransactionSortField` and `SortDirection`.
- `Transactions/ListTransactions/TransactionListCursor.cs` — cursor position with `Encode` / `TryDecode`.
- `Transactions/ListTransactions/ListTransactionsValidator.cs` — parsing and validation, including the cursor.
- `Transactions/ListTransactions/ListTransactionsHandler.cs` — fetches `pageSize + 1` rows and builds `nextCursor`.

**Infrastructure**
- `Persistence/Migrations/20261218132456_AddTransactionListIndexes.cs` (+ `.Designer.cs`)

**API**
- `Endpoints/Contracts/ListTransactionsRequest.cs` — `[AsParameters]` record, every value bound as text, with OpenAPI descriptions.

**Tests**
- Unit: `ListTransactionsValidatorTests`, `ListTransactionsHandlerTests`, `TransactionListCursorTests`, `IdentifierRulesTests`
- Integration: `Persistence/EfTransactionRepositoryListTests`, `Endpoints/ListTransactionsEndpointTests`

### Modified
- `Application/Transactions/Abstractions/ITransactionRepository.cs` — new `ListAsync(criteria, limit, ct)`.
- `Application/Transactions/CreatePurchase/CreatePurchaseValidator.cs` — uses `IdentifierRules`; `MaxMerchantReferenceLength` made public for reuse. Behaviour unchanged (all existing tests pass).
- `Application/DependencyInjection.cs` — registers the validator (singleton, stateless) and the handler.
- `Infrastructure/Transactions/EfTransactionRepository.cs` — `ListAsync` with filters, keyset condition, sorting and projection.
- `Infrastructure/Persistence/Configurations/TransactionConfiguration.cs` — the new index; model snapshot updated.
- `Api/Endpoints/TransactionEndpoints.cs` — `GET /api/transactions` (`ListTransactions`).
- `UnitTests/TestDoubles/InMemoryTransactionRepository.cs` — `ListAsync` (default sort with keyset) plus `LastListCriteria` / `LastListLimit` for handler tests.
- `docs/tasks/README.md` — Task 004 In Review; Task 025 Completed (merged in #6). Task 025 docs' status set to Completed.

---

## 3. Technical Decisions

1. **Keyset condition** `sortValue < c OR (sortValue = c AND id < cursorId)` (mirrored for ascending). It is written as an OR rather than a PostgreSQL row comparison so EF can translate it for both sort fields. `Guid.CompareTo` translates to a `uuid` comparison, which PostgreSQL orders bytewise.
2. **One extra row** instead of a count. The handler asks for `pageSize + 1`; if the extra row exists, `nextCursor` is built from the last *returned* item. The repository knows nothing about cursors' encoding.
3. **Cursor contents and format.** The cursor holds `v` (version 1), sort field, direction, and the last item's `createdAtUtc` (full 100 ns precision, UTC), `amount` and `id`. It is JSON, base64url-encoded, max 512 chars. Both sort values are always stored, so one cursor type serves every sort.
4. **Cursor bound to the sort, not to filters.** A sort mismatch is rejected (`400`), because the position would be meaningless. Filters aren't encoded: changing them only moves the start position of a still correctly filtered list (documented).
5. **Unsigned cursor.** Tampering only changes the start position within the caller's own filter, so signing would add key management for no gain.
6. **Strict decoding.** Unknown versions, unknown or numeric enum values (`allowIntegerValues: false`), non-UTC timestamps, empty IDs, malformed base64/JSON and overlong tokens are all rejected.
7. **Index includes `id`** — `(merchant_id, created_at_utc, id)` matches the default sort and keyset condition for the common per-merchant query.
8. **Projection in two steps.** `Currency` and `MaskedPan` are value-converted types, so the query selects the converted values and the mapping to `TransactionSummaryDto` (`.Code`, `.Value`) happens in memory on the page of rows. The SQL still selects only the needed columns.
9. **Enum names only, strict date-times, empty parameters ignored.** As documented in requirements §3.4. `+` in offsets must be sent as `%2B`.
10. **Test isolation.** The Testcontainers database is shared, so each list test uses its own random GUID merchant ID (relies on the 36-char ID limit from #6). Expected tie-break orders compare IDs as ordinal strings, matching PostgreSQL's `uuid` order.

---

## 4. Verification

| Check | Result |
|---|---|
| `dotnet build -c Release` | Succeeded, 0 warnings, 0 errors |
| `dotnet test` — UnitTests | **202 passed**, 0 failed (133 before the task) |
| `dotnet test` — IntegrationTests (Testcontainers `postgres:17-alpine`) | **53 passed**, 0 failed (30 before the task) |
| `dotnet format --verify-no-changes` | Passed |
| Migration | Reviewed: creates/drops only `ix_transactions_merchant_id_created_at_utc_id`. `MigrationTests` confirm no pending model changes. |
| SQL | An integration test captures the executed SQL (with a cursor) and confirms `transaction_events` is never queried. All four sorts run with cursors against PostgreSQL, which would throw on untranslatable expressions. |

Covered by integration tests: reading all pages via cursors (pages of 1 and 2, including cursors between equal sort values); a transaction created between page requests doesn't shift the next page; cursor reuse with a different sort returns `400`.

**Not done:** a manual smoke test against the Docker Compose environment. The endpoint is exercised over HTTP against PostgreSQL by the integration tests.

---

## 5. Known Limitations

- No total count and no page numbers; the frontend should use next-page / "load more" navigation.
- Forward paging only.
- Amount filters ignore currency unless `currency` is also given.
- Amount sorting has no dedicated index (fine at simulator volumes).
- No search by card number or last four digits (out of scope).

---

## 6. Follow-up

- **Task 013:** event history as its own query.
- **Task 017 / 022:** frontend dashboard and transaction list on this endpoint (next-page navigation).
- Possible later: a count/statistics endpoint if the UI needs totals; backward cursors; an `(amount, id)` index if amount sorting becomes common.
