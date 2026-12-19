
# Implementation Plan — Task 004: Transaction History and Filtering

**Task ID:** 004
**Status:** Approved (2026-12-18), revised the same day: cursor paging replaces offset paging (see §0)

---

## 0. Revision — Cursor Paging (2026-12-18)

After the first implementation with offset paging, the developer asked for cursor paging instead. Changes compared with the originally approved plan:

| Area | Before (offset) | Now (cursor / keyset) |
|---|---|---|
| Request | `page`, `pageSize` | `pageSize`, `cursor` |
| Response | `PagedResult<T>`: `items`, `page`, `pageSize`, `totalCount`, `totalPages` | `CursorPage<T>`: `items`, `pageSize`, `nextCursor`, `hasMore` |
| Query | `COUNT` + `OFFSET`/`LIMIT` | Keyset condition on `(sort value, id)` + `LIMIT pageSize + 1`; no `COUNT` |
| Cursor | — | `TransactionListCursor`: version, sort field, direction, last item's `createdAtUtc`, `amount` and `id`; JSON, base64url-encoded |
| Index | `(merchant_id, created_at_utc)` | `(merchant_id, created_at_utc, id)` |

The sections below describe the current design.

---

## 1. Approach

Add a read-only use case, `ListTransactions`, in the Application layer. The endpoint binds query parameters into a request object, the handler validates them into typed criteria (decoding the cursor), and a repository method runs one filtered, sorted, keyset-limited projection in PostgreSQL.

No domain changes are needed.

```
GET /api/transactions?...
  → TransactionEndpoints (bind ListTransactionsRequest, call handler)
  → ListTransactionsHandler
      → ListTransactionsValidator: raw strings → TransactionListCriteria (incl. decoded cursor), or field errors
      → ITransactionRepository.ListAsync(criteria, limit: pageSize + 1)
      → trims to pageSize; if a row was left over, encodes nextCursor from the last kept item
  ← CursorPage<TransactionSummaryDto>
```

---

## 2. Application Layer

New folder `Application/Transactions/ListTransactions/`:

| Type | Purpose |
|---|---|
| `ListTransactionsQuery` | Raw input: nullable strings for every parameter, `string[]` for `status`. Mirrors the query string. |
| `ListTransactionsValidator` | Parses and validates the query. Returns either typed criteria or field errors keyed by parameter name. Reuses the identifier pattern and `Currency.IsSupported` / `Money` precision rules from purchase validation. |
| `TransactionListCriteria` | Typed, validated criteria: enums, `DateTime` (UTC), decimals, page size, optional cursor position (`After`), sort field and direction. |
| `TransactionListCursor` | The position after the last item: sort field, direction, `CreatedAtUtc`, `Amount`, `Id`. `Encode()` / `TryDecode()` as versioned JSON in base64url. |
| `TransactionSortField` | Enum: `CreatedAt`, `Amount`. |
| `SortDirection` | Enum: `Ascending`, `Descending`. |
| `IListTransactionsHandler` / `ListTransactionsHandler` | Validates, asks the repository for `pageSize + 1` rows, builds `nextCursor`. Returns `Result<CursorPage<TransactionSummaryDto>>`. |

Shared types:

- `Application/Common/CursorPage<T>`: `Items`, `PageSize`, `NextCursor`, and computed `HasMore`. Reusable by later list endpoints (merchants, terminals, cards).
- `Application/Transactions/TransactionSummaryDto`: the fields in requirements §3.2.

Refactoring:

- The identifier rule (1–36 chars, `[A-Za-z0-9_-]`) is currently private to `CreatePurchaseValidator`. Move it to a small shared `IdentifierRules` class next to `CardNumberRules`, so both validators use the same rule.

`ITransactionRepository` gets one new method:

```csharp
Task<IReadOnlyList<TransactionSummaryDto>> ListAsync(TransactionListCriteria criteria, int limit, CancellationToken cancellationToken);
```

The repository only returns rows; cursor encoding and the "one extra row" rule stay in the Application layer.

Returning a DTO from the repository is a deliberate read-side shortcut: it lets Infrastructure project straight into the summary without loading aggregates and their events. A separate query service interface was considered and rejected as an extra abstraction with a single caller.

DI: register `ListTransactionsValidator` and `IListTransactionsHandler` in `AddApplication`.

---

## 3. Infrastructure

`EfTransactionRepository.ListAsync`:

1. Start from `Transactions.AsNoTracking()`.
2. Apply each filter that is set (`Where`). `status` uses `Contains` on the parsed list.
3. If a cursor is set, add the keyset condition. For `createdAt desc`: `created_at_utc < c OR (created_at_utc = c AND id < cursorId)`; the other three sorts are analogous. `Guid.CompareTo` translates to a `uuid` comparison.
4. Sort by the chosen field with `Id` as the tie-breaker, in the same direction.
5. `Take(limit)`.
6. `Select` into `TransactionSummaryDto`. Projecting means EF doesn't load the owned events.

An integration test captures the executed SQL to confirm there is no access to `transaction_events`. EF throws on untranslatable `Where` clauses, so the integration tests also prove the keyset runs in SQL.

### Migration `AddTransactionListIndexes`

| Index | Columns | Reason |
|---|---|---|
| `ix_transactions_merchant_id_created_at_utc_id` | `(merchant_id, created_at_utc, id)` | The most common query: one merchant's history, newest first, continued by keyset |

The existing `ix_transactions_created_at_utc` covers the unfiltered default list. No other indexes for now; the simulator's data volume doesn't justify them.

---

## 4. API Layer

`Api/Endpoints/Contracts/ListTransactionsRequest.cs`: a record bound with `[AsParameters]`. Every property is a nullable string (`status` is `string[]?`), so bad values reach the validator instead of failing during binding. It maps to `ListTransactionsQuery`.

`TransactionEndpoints`:

```csharp
group.MapGet("/", ListTransactionsAsync)
    .WithName("ListTransactions")
    .WithSummary("List simulated transactions")
    .WithDescription("...paging, filters, sorting...")
    .Produces<CursorPage<TransactionSummaryDto>>()
    .ProducesValidationProblem();
```

- Parameter descriptions document the allowed values and formats (`[Description]` on the request properties, as in `CreatePurchaseRequest`).
- The handler stays three lines: bind, call, map the result.

---

## 5. Testing Strategy

### Unit tests

`ListTransactionsValidatorTests`:
- Defaults (size 20, no cursor, `createdAt` descending) when nothing is given.
- Cursor: decoded when it matches the sort; malformed or issued for a different sort → error keyed `cursor`.
- Each parameter: valid values parse correctly; invalid values produce an error keyed by that parameter only.
- Case-insensitive enum, currency and sort values.
- Repeated `status` values.
- Date-times: `Z` and explicit offsets are converted to UTC; values without an offset are rejected.
- Cross-field rules: `createdTo` must be after `createdFrom`; `maxAmount` ≥ `minAmount`.
- `pageSize` limits (0, 1, 100, 101).

`ListTransactionsHandlerTests`: an invalid query returns a validation error without calling the repository; a valid query asks for `pageSize + 1` rows; `nextCursor` is set only when more rows exist and points after the last item; following cursors reads every item once.

`TransactionListCursorTests`: encode/decode round trip (100 ns timestamps), URL-safe token, rejection of malformed, overlong, wrong-version, unknown-enum, numeric-enum, non-UTC and empty-ID payloads.

The in-memory repository test double gets a simple LINQ implementation of `ListAsync` so the handler tests can run.

### Integration tests (Testcontainers PostgreSQL)

The database is shared across tests, so each test uses **its own random merchant ID** (a GUID, now that IDs allow 36 chars) and filters by it. This keeps tests isolated without cleaning the database.

`EfTransactionRepositoryListTests` (seeded through the repository, with explicit timestamps):
- Each filter alone, and several combined.
- `createdFrom` inclusive and `createdTo` exclusive at the exact boundary.
- Sorting by both fields in both directions, including tie-breaking on equal values.
- Cursor paging: every row read exactly once; sorting with pages of one (cursor between ties); a transaction created between pages does not shift the next page; `limit` caps rows.
- Items have no events; the generated SQL (including the keyset condition) doesn't touch `transaction_events`.

`ListTransactionsEndpointTests` (through HTTP):
- Purchases created through `POST` appear in `GET /api/transactions?merchantId=…` with the right summary fields.
- Default sort is newest first.
- Following `nextCursor` with filters and sorting; a cursor reused with another sort returns `400`.
- Invalid parameters return `400` with field keys.
- OpenAPI contains the operation and its parameters.

`MigrationTests` already checks that the model has no pending changes.

---

## 6. Implementation Steps

1. `CursorPage<T>`, `TransactionSummaryDto`, `IdentifierRules` refactor (with tests).
2. Query, criteria, cursor, validator and handler (with unit tests).
3. `ListAsync` in `EfTransactionRepository` and the test double.
4. Migration `AddTransactionListIndexes`; review the SQL.
5. Endpoint, request contract and OpenAPI descriptions.
6. Integration tests.
7. `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes`, and a manual smoke test in Docker Compose.
8. `implementation-notes.md` and the task registry update.

---

## 7. Risks

| Risk | Mitigation |
|---|---|
| No total count or page numbers for the UI | Show "load more" / next-page navigation. A separate count endpoint can be added if the frontend needs totals. |
| Filters changed while paging with an old cursor | Documented: keep filters unchanged; the result is still correctly filtered, only the start position carries over. |
| Tests interfering through the shared database | Each test filters by its own random merchant ID. |
| Client-side evaluation of a filter or the keyset | EF throws for untranslatable `Where`; the integration tests run every sort with cursors against PostgreSQL. |

---

## 8. Open Questions

None. Resolved 2026-12-18: branch from `main` after #6; scope approved; cursor paging chosen over offset paging.
