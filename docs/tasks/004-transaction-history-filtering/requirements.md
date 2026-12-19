
# Task 004 – Transaction History and Filtering

**Task ID:** 004  
**Status:** Completed  
**Priority:** Medium  
**Area:** Backend / API  
**Type:** Feature / Query

---

## 1. Objective

Let clients browse the history of simulated transactions: a paged list that can be filtered and sorted.

So far, a transaction can only be read by its ID (`GET /api/transactions/{id}`, Task 003). The frontend transaction list (Tasks 017 and 022) and testers looking for "all declined purchases on terminal X today" need a list endpoint.

---

## 2. Approved Scope Decisions (2026-12-18)

| Topic | Decision |
|---|---|
| Branch | `feature/transaction-history`, from `main` (Task 025 merged in #6). |
| Pagination (changed 2026-12-18) | **Cursor (keyset) paging**: `pageSize` plus an opaque `cursor`; the response returns `nextCursor` and `hasMore`. No total count, forward only. Pages don't shift when new transactions arrive (the planned automatic generation and live monitoring create transactions continuously), and every page costs the same. This replaces the originally approved offset paging. |
| List item shape | A lighter **summary** item without processing events. Full details stay on `GET /api/transactions/{id}`. |
| Query validation | Query parameters are bound as strings and validated in the Application layer, so invalid values return the usual `400` `ValidationProblemDetails` (the same approach as `CreatePurchaseRequest`). |
| New packages | None. |

---

## 3. Functional Requirements

### 3.1 List endpoint

`GET /api/transactions` returns a page of simulated transactions.

Response body:

```json
{
  "items": [ /* transaction summaries */ ],
  "pageSize": 20,
  "nextCursor": "eyJ2IjoxLCJzIjoiQ3JlYXRlZEF0Ii…",
  "hasMore": true
}
```

- To read the next page, repeat the request with `cursor=<nextCursor>`, keeping the other parameters.
- On the last page, `nextCursor` is `null` and `hasMore` is `false`.
- An empty result returns `200` with `items: []`, `nextCursor: null` and `hasMore: false`.

### 3.2 Transaction summary

Each item contains:

| Field | Notes |
|---|---|
| `id` | |
| `type`, `status`, `processingOutcome` | Enum names, as in `TransactionDto` |
| `amount`, `currency` | |
| `merchantId`, `terminalId` | |
| `maskedPan` | Masked only |
| `merchantReference` | Nullable |
| `acquirerResponseCode` | Nullable (no response, e.g. not yet processed) |
| `createdAtUtc`, `completedAtUtc` | `completedAtUtc` is nullable |
| `simulated` | Always `true` |

Processing events, the acquirer message and the authorization code are **not** included in the list.

### 3.3 Paging

| Parameter | Default | Rules |
|---|---|---|
| `pageSize` | `20` | Integer from 1 to 100 |
| `cursor` | none (first page) | The `nextCursor` value of a previous response. Opaque: clients must not build or change it. |

- Paging is **keyset-based**: the cursor holds the sort settings and the last item's sort value and ID, and the next page continues strictly after that position. New transactions created between requests therefore never shift or repeat items.
- A cursor is only valid with the `sortBy` and `sortDirection` it was issued for. Using it with a different sort returns `400` (field `cursor`).
- Filters aren't encoded in the cursor. Changing filters between pages continues the new list from the same position. Clients should keep filters unchanged while paging.
- Paging is forward only; there is no previous-page cursor and no total count.
- The cursor isn't signed. Altering it only changes where the (still filtered) list continues, so it has no security impact. Malformed cursors return `400`.

### 3.4 Filters

All filters are optional and combined with AND.

| Parameter | Match | Rules |
|---|---|---|
| `merchantId` | Exact | Same format as on purchase creation (1–36 chars, letters, digits, `-`, `_`) |
| `terminalId` | Exact | Same as `merchantId` |
| `status` | Any of the given values | Repeatable (`?status=Declined&status=Failed`). Values are `TransactionStatus` names, case-insensitive. |
| `type` | Exact | `TransactionType` name, case-insensitive |
| `processingOutcome` | Exact | `ProcessingOutcome` name, case-insensitive |
| `currency` | Exact | A supported ISO 4217 code (`EUR`, `USD`, `GBP`), case-insensitive |
| `merchantReference` | Exact | Up to 64 chars |
| `createdFrom` | `createdAtUtc >= createdFrom` (inclusive) | ISO 8601 date-time **with** an offset or `Z` |
| `createdTo` | `createdAtUtc < createdTo` (exclusive) | Same as `createdFrom`. Must be later than `createdFrom` when both are given. |
| `minAmount` | `amount >= minAmount` | Decimal > 0, at most 2 decimal places |
| `maxAmount` | `amount <= maxAmount` | Same as `minAmount`. Must be ≥ `minAmount` when both are given. |

- Date-times without an offset (e.g. `2026-12-18T10:00:00`) are rejected, because they are ambiguous. Values with an offset are converted to UTC. Seconds are required; fractional seconds are optional.
- In a query string, `+` decodes to a space, so a positive offset must be sent URL-encoded (`%2B02:00`), or the value given in UTC with `Z`.
- Enum names only: numeric values such as `status=2` are rejected.
- Empty parameters (e.g. `?merchantId=`) are treated as not given, which suits forms with blank fields.
- Amount filters compare the number only. To compare amounts meaningfully, combine them with `currency`.
- Unknown query parameters are ignored.

### 3.5 Sorting

| Parameter | Default | Values |
|---|---|---|
| `sortBy` | `createdAt` | `createdAt`, `amount` (case-insensitive) |
| `sortDirection` | `desc` | `asc`, `desc` (case-insensitive) |

The transaction `id` is always added as a tie-breaker in the same direction, so pages are stable when values are equal.

### 3.6 Errors

- Any invalid parameter returns `400` `ValidationProblemDetails` with an error per field. Field keys are the query parameter names.
- Error messages never echo card data (filters never accept card data).

---

## 4. Technical Constraints

- Follow the root and backend `CLAUDE.md`:
  - The endpoint is thin; filtering, paging and validation live in the Application layer.
  - Endpoints never access `DbContext`. The query runs in Infrastructure behind an Application abstraction.
  - EF Core entities are never exposed; the list returns DTOs.
- The list query is a **projection**: it does not load processing events.
- Filtering, sorting and the keyset condition run in the database, not in memory. No `COUNT` query.
- Add a database index for the most common query (merchant + date, plus the ID for keyset paging). This needs a migration.
- OpenAPI documents every parameter, its allowed values and the response shape.

---

## 5. Out of Scope

- Offset paging, page numbers, total counts and backward paging
- Free-text search, partial matches, and searching by card number or last four digits
- Filtering by fields of entities that don't exist yet (merchant name, terminal location; Tasks 005–007)
- Filtering by acquirer response code
- Event history as a separate queryable feature (Task 013)
- Statistics and aggregates (dashboard, Task 017)
- Export (CSV etc.)
- The frontend list screen (Task 022)

---

## 6. Acceptance Criteria

- [ ] `GET /api/transactions` returns a paged list of summaries in the documented shape, sorted by `createdAt` descending by default.
- [ ] `pageSize` works with the documented default and limits. Following `nextCursor` reads every matching transaction exactly once, and the last page has `nextCursor: null` and `hasMore: false`.
- [ ] Transactions created while paging don't shift or repeat items on later pages.
- [ ] A malformed cursor, or a cursor used with a different sort, returns `400` keyed `cursor`.
- [ ] Each filter in §3.4 works alone and in combination (integration-tested against PostgreSQL).
- [ ] `status` accepts several values.
- [ ] `createdFrom` is inclusive and `createdTo` exclusive. Values without an offset are rejected.
- [ ] Sorting by `createdAt` and `amount`, ascending and descending, is stable across pages, including ties.
- [ ] Invalid parameters return `400` `ValidationProblemDetails` keyed by parameter name.
- [ ] List items contain no events and no full PAN. The query does not load events.
- [ ] A migration adds the merchant/date/ID index, and the model has no pending changes.
- [ ] OpenAPI documents the endpoint, its parameters and the cursor-paged response.
- [ ] `dotnet build`, `dotnet test` and `dotnet format --verify-no-changes` pass.
