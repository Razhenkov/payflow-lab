# PayFlow Lab — Web

React frontend for the PayFlow Lab payment **simulator**. No real payments are processed and no money moves.

Stack: Vite, React, TypeScript (strict), MUI, TanStack Query, React Router, Vitest + React Testing Library, oxlint.

## Run locally

Requirements: Node.js 24+, and the PayFlow Lab API running.

```bash
# 1. Start the API (from the repository root)
docker compose up -d

# 2. Start the web app (from frontend/payflowlab-web)
npm install
npm run dev          # http://localhost:5173
```

The app calls `/api/...` on its own origin; the Vite dev server forwards those requests to the API, so the backend needs no CORS setup.

### Configuration

Copy `.env.example` to `.env.local` (git-ignored) to override:

| Variable | Default | Purpose |
|---|---|---|
| `VITE_API_BASE_URL` | `/api` | API base URL used by the browser. Visible to browser code: no secrets. |
| `VITE_API_PROXY_TARGET` | `http://localhost:8080` | Where the dev server forwards `/api`. Use `http://localhost:5059` when the API runs from Visual Studio / `dotnet run`. |

## Scripts

| Command | What it does |
|---|---|
| `npm run dev` | Dev server with hot reload and the API proxy |
| `npm run build` | Type-check and production build into `dist/` |
| `npm run preview` | Serve the production build locally |
| `npm run lint` | oxlint |
| `npm run typecheck` | TypeScript project check |
| `npm test` | Vitest (once); `npm run test:watch` to watch |

## Structure

```
src/
├── app/            providers, router, config
├── components/     shared layout
├── features/
│   └── transactions/   api, queries, hooks, components, pages, utils, types
├── lib/            API client
├── pages/          app-level pages (not found)
├── theme/          MUI theme
└── test/           test setup and helpers
```
