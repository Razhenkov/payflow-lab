
# Task 018 – Purchase Transaction Interface (Simulated Checkout)

**Task ID:** 018  
**Status:** In Review  
**Priority:** High  
**Area:** Frontend  
**Type:** Feature

---

## 1. Objective

Let users create a **simulated purchase** from the web app, see the simulated acquirer's outcome immediately, and find it in the transaction list.

It uses the existing backend endpoint `POST /api/transactions/purchases` (Tasks 002/003); no backend changes.

---

## 2. Approved Scope Decisions (2026-12-19)

| Topic | Decision |
|---|---|
| Page and route | **"Simulate a purchase"** at `/transactions/new`. Titled and styled as a **simulator tool**, not a shop checkout, to satisfy the rule that no UI may look like a real payment interface. |
| Card input | A **select of predefined simulator test cards** (default), plus an optional "Custom simulator card" text field. No cardholder name, expiry, CVV/CVC or PIN fields, ever. |
| Merchant / terminal | Free-text IDs with defaults (`MERCHANT-001`, `TERM-001`), because merchants and terminals aren't entities yet (Tasks 005–006). |
| Idempotency | The page generates the required `Idempotency-Key` per purchase attempt and **reuses it when the user retries** after a network error, so a retry can't create a duplicate. A new key is generated after a completed purchase or when the form changes. |
| Form handling | Plain React state and MUI inputs; **no form library** (none is installed; adding one needs approval). |
| Navigation | A small nav in the app bar: "Transactions" and "Simulate purchase". |
| Branch | `feature/frontend-purchase`, from `main` (Task 015 merged in #8). |

---

## 3. Functional Requirements

### 3.1 Form

| Field | Input | Client-side checks (usability only; backend validation is authoritative) |
|---|---|---|
| Merchant ID | Text, default `MERCHANT-001` | Required; 1–36 chars; letters, digits, `-`, `_` |
| Terminal ID | Text, default `TERM-001` | Same as merchant ID |
| Amount | Number with 2 decimals | Required; > 0; at most 999,999.99; at most 2 decimal places |
| Currency | Select: EUR, USD, GBP | Required |
| Simulator card | Select of test cards, or "Custom simulator card" | Required |
| Custom card number | Text, shown only for the custom option | 13–19 digits, starts with the simulator range `999999`, passes Luhn |
| Merchant reference | Text, optional | Up to 64 chars |

- Predefined test cards (all fictional, simulator range, Luhn-valid), shown masked with a label, e.g. "Simulator test card — 999999******7893".
- Card numbers are never stored (no browser storage, no URL, no logs) and the full number is never displayed after submission; results show the masked PAN from the API.
- The submit button reads **"Run simulated purchase"**. It is disabled while submitting (no double submission) and shows progress.

### 3.2 Result

After `201 Created` (or `200` replay), show a result panel:

- Status (same label + icon as the list), processing outcome, amount, masked PAN.
- Acquirer response code, message and authorization code, when present.
- The processing events in order (type, time, description).
- A clear note: "Simulated result — no money moved."
- When the API replays an earlier request (`Idempotent-Replayed: true`), say so.
- Actions: **"Simulate another purchase"** (clears the result, keeps merchant/terminal/currency, new idempotency key) and **"View transactions"** (to `/transactions`).
- The transaction list is refreshed (cached list queries invalidated).

A declined, failed or timed-out simulation is a **successful request** (`201`) with that business status; it's shown as a result, not as an error.

### 3.3 Errors

- `400`: field errors from the API's `ValidationProblemDetails` are shown under the matching fields (keys are the JSON names, e.g. `amount`, `cardNumber`); unknown keys appear in a summary.
- `409` (idempotency key reused with different data): explain and offer to retry with a new key.
- Network failure / `5xx`: friendly message with **Retry**, which resends with the **same** idempotency key.
- Entered values are kept after any error.

### 3.4 Safety and accessibility

- Visible notice on the page: simulator only, use fictional simulator cards, never enter a real card number.
- Labels and helper texts on every input; errors linked to inputs; keyboard-only operable; focus moves to the result (or the error summary) after submit.

---

## 4. Technical Constraints

- Follow the root and frontend `CLAUDE.md`: TanStack Query `useMutation`, typed API client, feature folder `features/transactions`, MUI theme, strict TypeScript.
- Request and response types mirror the backend contract (`CreatePurchaseRequest`, `TransactionDto`).
- No new dependencies.
- No backend changes.

---

## 5. Out of Scope

- Selecting merchants, terminals or cards from stored entities (Tasks 005–007)
- Choosing acquirer scenarios or forcing outcomes (Tasks 008–009); outcomes depend on the backend's simulator configuration
- Transaction details page (`/transactions/:id`)
- Authorization/capture, refunds, reversals
- Playwright tests

---

## 6. Acceptance Criteria

- [ ] `/transactions/new` shows the form with defaults, the simulator notice, and a test-card select; there are no expiry/CVV/name/PIN fields.
- [ ] Submitting a valid form calls `POST /api/transactions/purchases` with an `Idempotency-Key` header and shows the outcome (status, response, events) with "no money moved".
- [ ] A retry after a network error reuses the same idempotency key; "Simulate another purchase" uses a new one.
- [ ] Client-side checks block obviously invalid input; API `400` field errors appear on the matching fields; `409` and network/server errors are explained.
- [ ] The submit button can't be triggered twice while a request is running.
- [ ] After a purchase, the transactions page shows it without a manual refresh.
- [ ] Navigation between "Transactions" and "Simulate purchase" works.
- [ ] `npm run lint`, `npm run typecheck`, `npm test` and `npm run build` pass.
