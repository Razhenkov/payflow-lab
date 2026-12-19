
# Implementation Plan — Task 015: Initial Frontend Setup and Transactions Page

**Task ID:** 015
**Status:** Approved (2026-12-19), implemented

---

## 1. Approach

Scaffold `frontend/payflowlab-web` with the official Vite `react-ts` template, add the approved libraries, then build one feature (`transactions`) with one page. Keep the structure from the frontend `CLAUDE.md`, but only create folders that are actually used.

---

## 2. Packages

| Purpose | Packages |
|---|---|
| Scaffold | `vite`, `react`, `react-dom`, `typescript`, `@vitejs/plugin-react`, ESLint config (from the template) |
| UI | `@mui/material`, `@mui/icons-material`, `@emotion/react`, `@emotion/styled` |
| Server state | `@tanstack/react-query` |
| Routing | `react-router` |
| Tests | `vitest`, `jsdom`, `@testing-library/react`, `@testing-library/user-event`, `@testing-library/jest-dom` |

Exact versions are whatever is current and stable at install time; they are pinned by `package-lock.json`. Fonts: the system font stack (no extra font package).

---

## 3. Structure

```
frontend/payflowlab-web/
├── .env.example                 VITE_API_BASE_URL=/api, VITE_API_PROXY_TARGET=http://localhost:8080
├── index.html
├── package.json                 scripts: dev, build, preview, lint, typecheck, test
├── tsconfig*.json               strict (template defaults + noUncheckedIndexedAccess)
├── vite.config.ts               React plugin, /api proxy, Vitest config (jsdom, setup file)
└── src/
    ├── main.tsx
    ├── app/
    │   ├── App.tsx              providers + router
    │   ├── providers/AppProviders.tsx   ThemeProvider, CssBaseline, QueryClientProvider
    │   ├── router/router.tsx    / → /transactions, /transactions, * → NotFoundPage
    │   └── config/env.ts        reads and checks VITE_API_BASE_URL
    ├── components/layout/AppLayout.tsx  app bar ("PayFlow Lab — Simulator"), content container
    ├── pages/NotFoundPage.tsx
    ├── lib/apiClient.ts         fetch wrapper: base URL, JSON, AbortSignal, typed ApiError (status, problem details)
    ├── theme/theme.ts           MUI theme (palette, typography, shape); status colours as tokens
    ├── test/setup.ts            jest-dom matchers
    └── features/transactions/
        ├── types/transaction.types.ts   TransactionSummary, TransactionStatus, CursorPage<T> (mirror backend)
        ├── api/transactions.api.ts      listTransactions({ pageSize, cursor }, signal)
        ├── transactions.queries.ts      transactionKeys factory + useTransactionsPage(cursor)
        ├── hooks/useCursorPagination.ts stack of cursors: next(cursor), previous(), reset(), current
        ├── utils/format.ts              formatAmount (Intl.NumberFormat), formatDateTime (local)
        ├── components/TransactionStatusChip.tsx  label + icon per status
        ├── components/TransactionsTable.tsx      presentational table
        └── pages/TransactionsPage.tsx            data + paging + states
```

---

## 4. Key Design Points

### API client and configuration
- `env.ts` reads `import.meta.env.VITE_API_BASE_URL` (default `/api`) once; components never see URLs.
- `apiClient.get<T>(path, { signal })` throws `ApiError` with the HTTP status and, when present, the RFC 7807 `title`/`detail`/`errors`. The UI maps it to a friendly message (network failure, `400`, `5xx`).
- Vite proxy: `/api` → `process.env.VITE_API_PROXY_TARGET ?? 'http://localhost:8080'` (the Docker Compose API port). Running the API from Visual Studio (`http://localhost:5059`) only needs a `.env.local` override.

### Data fetching
- Query key: `transactionKeys.list({ pageSize: 20, cursor })`.
- `placeholderData: keepPreviousData`, so the table keeps the previous rows while the next page loads.
- `staleTime: 30s`; TanStack Query passes its `signal` to `fetch` so abandoned requests are cancelled.
- Refresh = reset the cursor stack and `invalidateQueries(transactionKeys.lists())`.

### Cursor paging in the UI
- `useCursorPagination` keeps `cursors: (string | undefined)[]` with `[undefined]` for the first page. Next pushes `nextCursor`; Previous pops. Plain React state; no URL sync in v1.

### Status display
- `TransactionStatusChip`: MUI `Chip` with an icon and text label per status (`Approved` ✓, `Declined` ✕, `Pending` ⏳, `Failed` ⚠, `TimedOut` ⏱). Colours come from theme tokens; the label/icon carry the meaning.

### Safety
- Notice: "Simulated transactions — no real payments are processed and no money moves."
- Only `maskedPan` is rendered. Nothing is written to localStorage.

---

## 5. Testing (Vitest + React Testing Library)

`fetch` is mocked; no backend needed.

- `format.test.ts`: amounts per currency, date formatting.
- `useCursorPagination.test.ts`: next / previous / reset behaviour.
- `TransactionStatusChip.test.tsx`: every status renders its text label.
- `TransactionsPage.test.tsx`:
  - renders rows from the API (masked PAN, formatted amount, status label);
  - loading state, then data;
  - empty state;
  - error state and Retry triggering a new request;
  - Next requests `cursor=<nextCursor>`, Previous returns to the first page; buttons disabled correctly.
- `apiClient.test.ts`: success, problem-details error, network error.

---

## 6. Implementation Steps

1. Scaffold with `npm create vite@latest payflowlab-web -- --template react-ts`; enable strict extras; add scripts.
2. Install packages (§2).
3. App shell: providers, theme, router, layout, not-found page.
4. API client, env config, Vite proxy, `.env.example`.
5. Transactions feature: types, API, queries, pagination hook, components, page.
6. Tests.
7. `npm run lint`, `npm run typecheck`, `npm test`, `npm run build`; manual check against the API in Docker Compose (`docker compose up -d`, `npm run dev`).
8. `frontend/payflowlab-web/README.md`, implementation notes, task registry update.

---

## 7. Risks

| Risk | Mitigation |
|---|---|
| Backend list endpoint (Task 004) is not on `main` yet | Branch from `feature/transaction-history`, or merge Task 004 first (see §8). |
| API port differs (Docker 8080 vs Visual Studio 5059) | Proxy target configurable through `VITE_API_PROXY_TARGET`. |
| Production deployment needs the API on the same origin or CORS | Out of scope; decided with the frontend container (Docker task). `VITE_API_BASE_URL` can point to a full URL then. |

---

## 8. Open Questions

None. Resolved 2026-12-19: Task 004 merged (#7), branch from `main`; scope approved as written.
