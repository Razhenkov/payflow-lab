
# Implementation Plan — Task 018: Purchase Transaction Interface (Simulated Checkout)

**Task ID:** 018
**Status:** Approved (2026-12-19)

---

## 1. Approach

Add a "Simulate a purchase" page to the existing `transactions` feature. A controlled form builds a `CreatePurchaseRequest`, a TanStack Query mutation posts it with an idempotency key, and a result panel renders the returned `TransactionDto`.

```
/transactions/new
  SimulatePurchasePage
    PurchaseForm (controlled state, client checks)  ──submit──▶ useCreatePurchase (useMutation)
                                                               └▶ createPurchase(request, idempotencyKey)
                                                                   POST /api/transactions/purchases
    PurchaseResult (TransactionDto, replay flag)   ◀──success── invalidate transactionKeys.lists()
```

---

## 2. Backend Contract Used (unchanged)

`POST /api/transactions/purchases`

- Headers: `Content-Type: application/json`, `Idempotency-Key` (required, 1–64 visible ASCII chars).
- Body: `merchantId`, `terminalId`, `amount`, `currency`, `cardNumber`, `merchantReference?`.
- `201` → `TransactionDto` (new); `200` → `TransactionDto` + `Idempotent-Replayed: true` (replay).
- `400` → `ValidationProblemDetails` (`errors` keyed by JSON field names, plus `Idempotency-Key`).
- `409` → problem details (key reused with a different payload).

`TransactionDto`: the summary fields plus `acquirerResponse { responseCode, message, authorizationCode }` and `events [{ type, occurredAtUtc, description }]`.

---

## 3. Changes

### Shared
- `lib/apiClient.ts`: add `postJson<TBody, TResult>(path, body, { headers, signal })` returning `{ data, response }` (the page needs the `Idempotent-Replayed` header). Shares error handling with `getJson`.
- `components/layout/AppLayout.tsx`: nav buttons "Transactions" (`/transactions`) and "Simulate purchase" (`/transactions/new`) using `NavLink` (active state, `aria-current`).
- `app/router/routes.tsx`: route `transactions/new`.

### Feature `transactions`
| File | Purpose |
|---|---|
| `types/transaction.types.ts` | Add `CreatePurchaseRequest`, `TransactionDetails` (= `TransactionDto`), `AcquirerResponse`, `TransactionEvent`, `TransactionEventType`. |
| `api/transactions.api.ts` | `createPurchase(request, idempotencyKey)` → `{ transaction, replayed }`. |
| `transactions.queries.ts` | `useCreatePurchase()`: `useMutation`, invalidates `transactionKeys.lists()` on success. |
| `utils/simulatorCards.ts` | Predefined fictional test cards (number + label); `isSimulatorCardNumber()` (prefix `999999`, 13–19 digits, Luhn). |
| `utils/purchaseForm.ts` | Form state type, defaults, `validatePurchaseForm()` (client checks from requirements §3.1), `toCreatePurchaseRequest()`. |
| `hooks/useIdempotencyKey.ts` | Current key; `renew()`; the page renews after success or a form change, keeps it for retries. |
| `components/PurchaseForm.tsx` | Presentational form: fields, helper texts, field errors, submit button. |
| `components/PurchaseResult.tsx` | Outcome panel: status chip, response, events list, replay note, actions. |
| `pages/SimulatePurchasePage.tsx` | Wires form state, validation, mutation, key handling, error mapping, focus management. |

### Error mapping
- `ApiError` with `status === 400` and `problem.errors` → field errors by key; keys not in the form (e.g. `Idempotency-Key`) go to a form-level summary.
- `409` → form-level message + "Retry with a new key" (renews the key, resubmits).
- `network` / `5xx` → form-level message + "Retry" (same key).

### Idempotency key lifecycle
- Created with `crypto.randomUUID()` when the page opens.
- **Kept** for retries of the same form values.
- **Renewed** when: a purchase completes, the user edits any field after a failed attempt, or the user chooses "Simulate another purchase".
- Never persisted.

---

## 4. Safety

- Page title "Simulate a purchase", a "Simulator" chip, and an info notice: "This is a payment simulator. Use the fictional simulator test cards; never enter a real card number."
- Card select defaults to a test card; the custom field accepts only simulator-range numbers (checked client-side; the backend enforces it too).
- No name/expiry/CVV/PIN fields; `autoComplete="off"` on the card field so browsers don't offer saved real cards.
- The full card number lives only in component state until submit; results show the API's masked PAN.

---

## 5. Testing (Vitest + React Testing Library, mocked `fetch`)

- `simulatorCards.test.ts`: Luhn and prefix checks; every predefined card is valid.
- `purchaseForm.test.ts`: each client check; request mapping (custom vs predefined card, empty reference → omitted).
- `SimulatePurchasePage.test.tsx`:
  - renders defaults, notice and no CVV/expiry fields;
  - client errors block submission (no request sent);
  - success: request body and `Idempotency-Key` header; result shows status, response code, events, "no money moved";
  - declined result is shown as a result, not an error;
  - replay header → replay note;
  - `400` field errors appear under the right fields; values preserved;
  - network error → Retry reuses the same key;
  - "Simulate another purchase" → next request uses a new key;
  - submit button disabled while pending.
- `AppLayout` navigation test: links present and active state.

---

## 6. Implementation Steps

1. Types, API function, `postJson`, mutation hook.
2. Simulator cards and form utilities (with tests).
3. Idempotency key hook.
4. Form, result components and page; route and navigation.
5. Page tests.
6. `npm run lint`, `typecheck`, `test`, `build`; manual check (`npm run dev` with the API).
7. Implementation notes and task registry update.

---

## 7. Risks

| Risk | Mitigation |
|---|---|
| UI mistaken for a real payment form | Simulator wording, notice, test-card select, no sensitive fields, `autoComplete="off"`. |
| Duplicate purchases on retry | Idempotency key reused for retries; button disabled while pending. |
| Client checks drift from backend rules | Kept minimal and mirrored from the backend validator; backend `400` errors are always shown. |
| All simulations approve by default | Expected: the backend simulator declines only above `AcquirerSimulator:DeclineAboveAmount` when configured. Outcome control is Task 009. |

---

## 8. Open Questions

None. Resolved 2026-12-19: Task 015 merged (#8), branch from `main`; scope approved as written.
