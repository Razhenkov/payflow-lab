
# Implementation Notes — Task 015: Initial Frontend Setup and Transactions Page

**Task ID:** 015
**Status:** In Review
**Implemented:** 2026-12-19
**Branch:** `feature/frontend-transactions` (from `main` after #7)

---

## 1. Summary

`frontend/payflowlab-web` is a new Vite + React + strict TypeScript app with one page, `/transactions`. It lists simulated transactions from `GET /api/transactions`:

- Table columns: created (local time), status (label + icon), type, amount (formatted per currency), merchant, terminal, masked card, response code, reference. On small screens, type, terminal, response code and reference are hidden and the table scrolls inside its container.
- **Next / Previous / Refresh** on top of the backend's forward-only cursors. The page remembers visited cursors, so Previous needs no backend support.
- Loading (skeleton rows, `aria-busy`), background-refresh bar, empty state, and error state with **Retry** and friendly messages.
- A permanent "Simulated transactions only — no money moves" notice and a "Simulator" badge in the app bar.
- `/` redirects to `/transactions`; unknown routes show a not-found page.

No backend changes.

---

## 2. Packages

| Purpose | Packages (installed versions) |
|---|---|
| Template | `vite` 8, `react` / `react-dom` 19, `typescript` 7, `@vitejs/plugin-react` 6, `oxlint` 1 |
| UI | `@mui/material` 9, `@mui/icons-material` 9, `@emotion/react`, `@emotion/styled` |
| Data / routing | `@tanstack/react-query` 5, `react-router` 8 |
| Tests | `vitest` 5, `jsdom`, `@testing-library/react`, `@testing-library/user-event`, `@testing-library/dom`, `@testing-library/jest-dom` 8 |

All are in the approved stack. `npm install` reported 0 vulnerabilities.

---

## 3. Files

All under `frontend/payflowlab-web/`:

- **Config:** `package.json` (scripts `dev`, `build`, `preview`, `lint`, `typecheck`, `test`, `test:watch`), `vite.config.ts` (React, `/api` proxy, Vitest), `tsconfig.app.json` / `tsconfig.node.json` (`strict`, `noUncheckedIndexedAccess`), `.env.example`, `index.html` (title), `README.md`
- **App:** `src/main.tsx`, `src/app/App.tsx`, `src/app/router/routes.tsx`, `src/app/providers/AppProviders.tsx`, `src/app/providers/queryClient.ts`, `src/app/config/env.ts`, `src/vite-env.d.ts`
- **Shared:** `src/lib/apiClient.ts`, `src/theme/theme.ts`, `src/components/layout/AppLayout.tsx`, `src/pages/NotFoundPage.tsx`
- **Feature `transactions`:** `types/transaction.types.ts`, `api/transactions.api.ts`, `transactions.queries.ts`, `hooks/useCursorPagination.ts`, `utils/format.ts`, `components/TransactionStatusChip.tsx`, `components/TransactionsTable.tsx`, `pages/TransactionsPage.tsx`
- **Tests:** `src/test/setup.ts`, `src/test/renderWithProviders.tsx`, `lib/apiClient.test.ts`, `utils/format.test.ts`, `hooks/useCursorPagination.test.ts`, `components/TransactionStatusChip.test.tsx`, `pages/TransactionsPage.test.tsx`
- Removed template boilerplate (`App.tsx`, CSS, assets, `public/icons.svg`).

---

## 4. Technical Decisions and Deviations

1. **oxlint instead of ESLint.** The current Vite template ships oxlint; kept per the frontend `CLAUDE.md` ("respect the versions and configuration already installed"). The plan mentioned ESLint.
2. **Dev proxy, no CORS.** `VITE_API_BASE_URL` defaults to `/api`; the dev server forwards `/api` to `VITE_API_PROXY_TARGET` (default `http://localhost:8080`). The proxy target is read with `loadEnv(..., '')` in `vite.config.ts` and never reaches browser code.
3. **API client.** `getJson<T>` throws a typed `ApiError` (`network` or `http`, status, problem details) and lets aborts through. `describeError` maps errors to friendly messages and never shows raw exception text. Responses are trusted against the OpenAPI contract, not validated at runtime.
4. **Retries.** Network failures and 5xx are retried twice; 4xx never. `refetchOnWindowFocus` is off; `staleTime` is 30 s.
5. **Paging.** `placeholderData: keepPreviousData` keeps rows visible while the next page loads. Next is disabled while placeholder data is shown, so the previous page's cursor can't be pushed twice. Refresh resets the cursor stack and invalidates all transaction lists.
6. **Accessibility.** MUI `Alert` defaults to `role="alert"`. The permanent simulation notice uses `role="note"` so screen readers don't announce it as urgent; the error state keeps `role="alert"`. Statuses use a text label and an icon, not colour alone.
7. **Bundle size.** The production bundle is 527 kB (165 kB gzip), mostly MUI and the router, and Vite warns above 500 kB. With one page, code splitting isn't worth it yet; revisit when more routes are added.

---

## 5. Verification

| Check | Result |
|---|---|
| `npm run typecheck` | Passed (exit 0) |
| `npm run lint` (oxlint) | Passed, no findings (exit 0) |
| `npm test` (Vitest) | **34 passed**, 0 failed, in 5 files |
| `npm run build` | Succeeded; chunk-size warning (see §4.7) |

The page tests render the real routes with a mocked `fetch` and cover: data rendering (masked PAN, amount, status labels, `—` for missing values), skeleton loading, empty state, server error with Retry recovering, unreachable API, Next/Previous with the right cursors, Refresh back to page 1, the `/` redirect and the not-found page.

**Not verified:** the page in a browser against the running API. Claude's environment couldn't reach any local Docker port (every local port returned an empty reply, including unrelated containers), although the API container's logs show it serving `GET /api/transactions`. The developer should run `npm run dev` and open `http://localhost:5173`.

---

## 6. Known Limitations

- No filters, search or sorting controls (the API supports them).
- No transaction details page; rows are not clickable.
- The current page isn't kept in the URL; reloading the browser returns to page 1.
- No Playwright tests yet.
- No frontend container; production hosting (same origin or CORS) is undecided.

---

## 7. Follow-up

- Filters and sorting on the transactions page (part of Task 022).
- Transaction details page (`/transactions/:id`, Task 022).
- Playwright setup with the first end-to-end journey.
- Frontend service in Docker Compose.
