
# Task 015 – Initial Frontend Setup and Transactions Page

**Task ID:** 015  
**Status:** In Review  
**Priority:** High  
**Area:** Frontend  
**Type:** Feature / Setup

---

## 1. Objective

Create the PayFlow Lab web application and its first screen: a **single page that lists simulated transactions** from the backend (`GET /api/transactions`, Task 004).

This sets up the frontend foundation (project, tooling, providers, theme, API client, tests) with just enough UI to be useful. It also covers the first slice of Task 022 (transaction history screen).

---

## 2. Approved Scope Decisions (2026-12-19)

| Topic | Decision |
|---|---|
| Location | `frontend/payflowlab-web/` (as in the root and frontend `CLAUDE.md`). |
| Stack | Vite + React + TypeScript (strict), MUI, TanStack Query, React Router, Vitest + React Testing Library. All are in the approved stack; no other libraries. |
| Backend connection | **Vite dev-server proxy**: the app calls `VITE_API_BASE_URL` (default `/api`); in development Vite forwards `/api` to the API (default `http://localhost:8080`, configurable). No backend change (no CORS) is needed. |
| Paging UI | "Next" / "Previous" buttons on top of the backend's forward-only cursors. The page keeps the cursors it has already used, so "Previous" works without a backend change. No page numbers or totals (the API has none). |
| Filters | **None in v1.** Filters, search and sorting controls follow in a later task (the backend already supports them). |
| Routing | React Router with `/transactions` (the page), `/` redirecting to it, and a not-found page. |
| Playwright | Not in this task; needs a running backend and test data strategy. Added with the first end-to-end journey. |
| Docker | No frontend container yet; the app runs with `npm run dev`. |

---

## 3. Functional Requirements

### 3.1 Transactions page (`/transactions`)

- A table of transactions, newest first, 20 per page, with columns:

  | Column | Source |
  |---|---|
  | Created (local time) | `createdAtUtc` |
  | Status | `status` — label **and** icon, not colour alone |
  | Type | `type` |
  | Amount | `amount` + `currency`, formatted (e.g. `€25.50`) |
  | Merchant | `merchantId` |
  | Terminal | `terminalId` |
  | Card | `maskedPan` (masked as returned; never unmasked) |
  | Response code | `acquirerResponseCode` or `—` |
  | Reference | `merchantReference` or `—` |

- **Next** loads the following page (using `nextCursor`); disabled when `hasMore` is false.
- **Previous** goes back to the page before; disabled on the first page.
- **Refresh** reloads from the first page.
- A clear **"Simulated transactions — no real payments, no money moves"** notice on the page.

### 3.2 States

- Initial loading: skeleton rows or a progress indicator.
- Background refetch / page change: the current rows stay visible with a subtle progress indicator.
- Empty: a message explaining that no simulated transactions exist yet.
- Error (network failure, server error, `400`): a user-friendly message with a **Retry** action; no stack traces or raw backend exceptions.

### 3.3 Responsive and accessible

- Usable on desktop, tablet and phone: on narrow screens the table scrolls horizontally inside its container (the page itself doesn't).
- Semantic table markup, keyboard-accessible buttons, visible focus, sufficient contrast, accessible names on icon-only controls.

---

## 4. Technical Constraints

- Follow the root and frontend `CLAUDE.md` (feature-based structure, strict TypeScript, no `any`, TanStack Query for server state, MUI theme tokens, no hardcoded API URLs).
- API types mirror the backend contract exactly (`CursorPage<TransactionSummaryDto>`, enum names as strings).
- No sensitive data in browser storage or logs. Only masked PANs are ever shown (the API never returns full PANs).
- No changes to backend code.

---

## 5. Out of Scope

- Filters, search, sorting controls
- Transaction details page (`/transactions/:id`)
- Creating purchases from the UI
- Dashboard, navigation menu with other sections, other features
- Playwright end-to-end tests
- Frontend Docker image / compose service
- Authentication

---

## 6. Acceptance Criteria

- [ ] `frontend/payflowlab-web` is a Vite + React + TypeScript (strict) app with MUI, TanStack Query, React Router and Vitest configured.
- [ ] `npm run dev` with the API running shows `/transactions` listing transactions from `GET /api/transactions`.
- [ ] Next / Previous / Refresh work with cursor paging; buttons are disabled when not applicable.
- [ ] Loading, empty and error (with Retry) states are shown.
- [ ] Statuses are distinguishable without colour; the simulation notice is visible.
- [ ] The API base URL comes from `VITE_API_BASE_URL`; the proxy target is configurable; `.env.example` documents both.
- [ ] Unknown routes show a not-found page; `/` redirects to `/transactions`.
- [ ] `npm run lint`, `npm run typecheck`, `npm test` and `npm run build` pass.
