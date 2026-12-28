
# Implementation Notes — Task 018: Purchase Transaction Interface (Simulated Checkout)

**Task ID:** 018
**Status:** Completed
**Implemented:** 2026-12-19
**Branch:** `feature/frontend-purchase` (from `main` after #8)

---

## 1. Summary

New page **"Simulate a purchase"** at `/transactions/new`. It creates a simulated purchase through the existing `POST /api/transactions/purchases` endpoint and shows the outcome straight away. No backend changes.

- **Form:**
  - merchant ID and terminal ID (prefilled `MERCHANT-001` / `TERM-001`)
  - amount, and currency (EUR/USD/GBP)
  - simulator card, picked from four fictional test cards or as a custom simulator-range number
  - optional merchant reference
- **Result panel:**
  - status chip, amount, masked PAN, processing outcome
  - acquirer response code, message and authorization code
  - processing events
  - "Simulated result — no money moved", and a note when the API replayed an earlier request
  - "Simulate another purchase" and "View transactions"
- **Errors:**
  - API `400` field errors appear under the matching fields; unknown keys appear in a summary
  - `409` offers "Retry with a new key"
  - network and `5xx` errors offer "Retry" with the same key
  - input is kept after every error
- **Navigation:** "Transactions" and "Simulate purchase" in the app bar, with the active page marked (`aria-current`).
- After a successful purchase, cached transaction lists are invalidated, so the list shows the new transaction.

---

## 2. Files

All under `frontend/payflowlab-web/src/`.

**New**
- `features/transactions/pages/SimulatePurchasePage.tsx`: form state, validation, mutation, idempotency-key handling, error mapping, focus management
- `features/transactions/components/PurchaseForm.tsx`, `PurchaseResult.tsx`
- `features/transactions/components/ResponseCodeChip.tsx`: response code as a chip coloured by transaction status (list and result panel; added on request)
- `features/transactions/hooks/useIdempotencyKey.ts`
- `features/transactions/utils/simulatorCards.ts`: test cards, masking, Luhn, simulator-range check
- `features/transactions/utils/purchaseForm.ts`: form values, defaults, client checks, request mapping, API error mapping
- Tests: `utils/simulatorCards.test.ts`, `utils/purchaseForm.test.ts`, `components/ResponseCodeChip.test.tsx`, `pages/SimulatePurchasePage.test.tsx` (this one includes the navigation test)

**Changed**
- `lib/apiClient.ts`: shared `send()`; new `postJson()` returning data and the response; `409` message
- `features/transactions/types/transaction.types.ts`: `CreatePurchaseRequest`, `TransactionDetails`, `AcquirerResponse`, `TransactionEvent`, `TransactionEventType` (mirroring the backend DTOs)
- `features/transactions/api/transactions.api.ts`: `createPurchase()` reads the `Idempotent-Replayed` header
- `features/transactions/transactions.queries.ts`: `useCreatePurchase()` mutation
- `app/router/routes.tsx`: `transactions/new`
- `components/layout/AppLayout.tsx`: main navigation

---

## 3. Technical Decisions

1. **Idempotency key lifecycle.** `crypto.randomUUID()`, held in component state only. The key is:
   - **kept** when retrying after a network or `5xx` error, because the outcome is unknown and a retry must not create a duplicate;
   - **renewed** after a success, after a `400` (nothing was created), when any field changes after a failure, for "Retry with a new key" on `409`, and on "Simulate another purchase".
2. **Client checks mirror the backend validator:**
   - identifiers 1–36 characters `[A-Za-z0-9_-]`
   - amount > 0, at most 999,999.99, at most 2 decimals
   - card 13–19 digits, prefix `999999`, Luhn
   - reference at most 64 characters

   These are usability checks only; backend `400` errors are always shown.
3. **The amount is kept as text** in the form so partial input like `12.` can be typed; it's converted with `Number()` after validation.
4. **No form library.** Plain React state is enough for seven fields. `PurchaseForm` is presentational; the page owns state and behaviour.
5. **Focus management.** After a submit, focus moves to the result panel or to the error alert, for keyboard and screen-reader users. These are the only `useEffect`s, and they synchronise with the DOM.
6. **A declined, failed or timed-out simulation is a result, not an error.** The API returns `201` for all of them.

---

## 4. Safety

- Page title "Simulate a purchase" (not "Checkout"), plus the app-bar "Simulator" badge and a notice: "Use the fictional simulator test cards; never enter a real card number…".
- Card input is a select of fictional test cards, labelled with masked numbers only. The custom field accepts only simulator-range, Luhn-valid numbers and has `autoComplete="off"`, so browsers don't offer saved real cards.
- No cardholder name, expiry, CVV/CVC or PIN fields; a test asserts their absence.
- The full card number lives only in form state until submit. Results show the API's masked PAN, and a test asserts the full number isn't displayed. Nothing goes to storage, the URL or logs.

---

## 5. Verification

| Check | Result |
|---|---|
| `npm run typecheck` | Passed (exit 0) |
| `npm run lint` (oxlint) | Passed, no findings (exit 0) |
| `npm test` | **91 passed** in 9 files (57 new) |
| `npm run build` | Succeeded; bundle 630 kB (196 kB gzip), up from 527 kB; Vite's chunk-size warning |

The new page tests use a mocked `fetch`. They cover:
- defaults, the notice and no sensitive fields
- client errors blocking the request
- the request body, the `Idempotency-Key` header and the result
- a declined result, and the replay note
- `400` field mapping
- a network Retry reusing the key, and a changed form getting a new key
- `409` retry with a new key
- double-submit prevention
- "Simulate another purchase", and a custom card
- navigation with `aria-current`

The backend contract (fields, headers, status codes, error keys, limits) was checked against `TransactionEndpoints.cs`, `TransactionDto.cs`, `CreatePurchaseValidator.cs` and `Money.cs`.

**Not verified:** the page in a browser against the running API. Claude's environment can't reach local Docker ports (see Task 015 notes).

---

## 6. Known Limitations

- Outcomes depend on the backend simulator's configuration; by default every purchase is approved. Choosing outcomes is Task 009.
- Merchant and terminal are free text until Tasks 005–006.
- No transaction details page; the result panel is the only full view of a transaction.
- The bundle is now over Vite's 500 kB warning threshold. Lazy-loading the two pages is the natural next step.
- No Playwright tests.
