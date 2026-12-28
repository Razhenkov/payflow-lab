
# Task 028 – Merchant API Authentication (OpenIddict, JWT)

**Task ID:** 028  
**Status:** Approved (2026-12-29)  
**Priority:** High  
**Area:** Backend (small frontend dev-tooling change)  
**Type:** Feature + security  
**Depends on:** Task 005 (Merchants module)

---

## 1. Objective

Protect the PayFlow Lab API with **OAuth 2.0 access tokens (JWT)** issued by an **OpenIddict** authorization server that runs inside the existing API (a new **Identity** module).

- Each merchant can be given **API credentials** (client ID + secret).
- With them, the merchant requests a token (**client credentials** flow) and uses it to create and read **its own** simulated transactions; the token determines the merchant.
- An **admin client** manages merchants and credentials and can see all transactions.

Scope note: in this task the token holders are **API clients** (merchants and an admin client), not people. Human user accounts and login ("user management") are a possible later task; see §9.

---

## 2. Decisions Already Made (2026-12-29)

| Topic | Decision |
|---|---|
| Token holders | **Merchants as API clients**, OAuth 2.0 client credentials |
| Authorization server | **OpenIddict inside the existing API**, as the Identity module (no separate service) |
| Order | After Task 005 |

## 3. Approved Decisions (2026-12-29)

| Topic | Decision |
|---|---|
| New packages | `OpenIddict.AspNetCore` and `OpenIddict.EntityFrameworkCore` (latest stable supporting .NET 10, pinned when implementing). **ASP.NET Core Identity is not needed**: there are no user accounts or passwords in this task. |
| Token format | Signed **JWT** access tokens (OpenIddict access-token encryption **disabled**, so tokens are standard, inspectable JWTs), lifetime **15 minutes** (configurable). No refresh tokens (not used with client credentials). |
| Token validation | OpenIddict validation handler with the **local server** (same process), registered as the default authentication scheme. |
| Scopes | `transactions` (create and read own transactions) for merchant clients; `payflow.admin` (manage merchants and credentials, read all transactions) for the admin client. Admin tokens **cannot create purchases**. |
| Claims | `sub` = client ID, `merchant_id` = the merchant (merchant clients only), `scope`. |
| Merchant credentials | Created and rotated by the admin through the API; the **secret is shown once** and stored only as a hash (OpenIddict hashes client secrets). One active credential per merchant; rotating replaces it. |
| Admin client | Created at start-up from configuration (`Identity__AdminClient__ClientId` / `__ClientSecret`, environment variables / user secrets; never committed). If not configured, no admin client exists. |
| Where `merchantId` comes from | **Always from the token** (`merchant_id` claim). `merchantId` is **removed from the purchase request** contract (an extra `merchantId` property in the JSON is ignored, as unknown properties already are). |
| Suspended merchants | Token requests are refused (`invalid_client`); existing tokens stop working for purchases through the Task 005 check (`422`). |
| Data ownership | OpenIddict tables live in their **own schema `identity`**, managed by a separate `IdentityDbContext` and migrations, because OpenIddict entities are third-party and belong only to the Identity module. |
| Signing keys | **Development:** OpenIddict development certificates. **Other environments:** a signing certificate supplied by configuration is required; the app fails at start-up without it. Deployment-specific key management is out of scope. |
| Transport security | HTTPS is required by OpenIddict; the requirement is relaxed **only in Development**, because the Docker setup serves HTTP. |
| Frontend (dev only) | The browser must never hold a client secret. In development, the **Vite dev server** obtains a token with a **merchant client**, so purchases work. The credentials come from non-`VITE_` environment variables, so they aren't exposed to browser code. The dev server adds the `Authorization` header to proxied `/api` requests. The web app's own user login comes in a later task (§9). |
| Admin clients | A single admin client from configuration is enough for now. |

---

## 4. Functional Requirements

### 4.1 Token endpoint

- `POST /connect/token` (form-encoded, OAuth 2.0): `grant_type=client_credentials`, `client_id`, `client_secret`, `scope`.
- Success: `{ access_token, token_type: "Bearer", expires_in, scope }`.
- Errors as standard OAuth error responses: `invalid_client` (unknown client, wrong secret, suspended merchant), `invalid_scope` (scope not allowed for the client), `unsupported_grant_type`.
- Discovery: `/.well-known/openid-configuration` and the JWKS endpoint are available, so standard clients and token inspectors work.

### 4.2 Credential management (admin only)

| Method and path | Purpose | Success | Errors |
|---|---|---|---|
| `POST /api/merchants/{merchantId}/credentials` | Create or rotate the merchant's API credentials | `201` `{ clientId, clientSecret, createdAtUtc }`, **secret only in this response** | `404` merchant, `409` merchant suspended |
| `GET /api/merchants/{merchantId}/credentials` | Show whether credentials exist (`clientId`, `createdAtUtc`), never the secret | `200` | `404` merchant or no credentials |
| `DELETE /api/merchants/{merchantId}/credentials` | Revoke | `204` | `404` |

- Client IDs are generated (`mch_` + random), secrets are high-entropy random strings (≥ 32 bytes, base64url).
- Rotation invalidates the old secret immediately; already-issued tokens stay valid until they expire (≤ 15 min).

### 4.3 Endpoint protection

| Endpoint | Required |
|---|---|
| `GET /api/health`, `/connect/token`, discovery, OpenAPI document and Scalar UI | Anonymous |
| `POST /api/transactions/purchases` | `transactions` (merchant from the token); admin tokens → `403` |
| `GET /api/transactions`, `GET /api/transactions/{id}` | `transactions` (results **limited to the token's merchant**; another merchant's transaction returns `404`, not `403`, to avoid leaking existence) or `payflow.admin` (all) |
| `/api/merchants/**` incl. credentials | `payflow.admin` |

- Missing or invalid token → `401` with `WWW-Authenticate: Bearer`.
- Valid token without the required scope → `403`.
- Merchant token listing transactions with a `merchantId` filter for another merchant → `403`.

### 4.4 OpenAPI / Scalar

- The OpenAPI document declares an OAuth 2.0 **client credentials** security scheme with both scopes, and each protected operation states its scope.
- Scalar can request a token and send it ("Authorize"), so manual testing keeps working.

### 4.5 Frontend (development only)

- `vite.config.ts` proxy: when `PAYFLOW_DEV_CLIENT_ID` and `PAYFLOW_DEV_CLIENT_SECRET` (a **merchant** client's credentials) are set (in `.env.local`, not `VITE_`-prefixed), the dev server fetches a token, caches it until shortly before expiry, and adds `Authorization: Bearer …` to forwarded `/api` requests.
- Without them, requests go through unauthenticated and the page shows the `401` as an error ("The API requires authentication…").
- The purchase page drops the Merchant ID field and no longer sends `merchantId`; the result shows the merchant the API used.
- No token or secret ever reaches browser code, storage or logs.

---

## 5. Security Requirements

- Client secrets are never logged, never returned after creation, and stored only hashed.
- Tokens and `Authorization` headers are never logged (check existing request logging).
- No secrets in the repository: the admin client and dev frontend credentials come from environment variables / user secrets; `.env.example` contains placeholders only.
- Token lifetime is short (15 min default) and configurable.
- This is a simulator: tokens grant access to simulated data only; no claim of production-grade security or PCI compliance.

---

## 6. Non-Functional Requirements

- The Identity module follows ADR-001: other modules don't use OpenIddict types. Transactions gets the current merchant through a small abstraction (`ICurrentClient`: `MerchantId?`, `IsAdmin`), implemented in the API layer from the claims.
- Identity uses the Merchants module only through `IMerchantDirectory` (Task 005).
- Migrations for `IdentityDbContext` are applied at start-up in Development, like the main context.

---

## 7. Out of Scope

- Human user accounts, passwords, login UI, authorization code + PKCE, ASP.NET Core Identity
- Production frontend authentication (backend-for-frontend or user login)
- Refresh tokens, token revocation lists / introspection for third parties
- Multiple credentials per merchant, credential expiry policies
- Rate limiting, audit log of credential operations (candidates for later)
- Production key management (Key Vault, certificate rotation)

---

## 8. Acceptance Criteria

- [ ] A merchant client with valid credentials obtains a JWT from `/connect/token`; wrong secret, unknown client, suspended merchant and disallowed scope are rejected with standard OAuth errors.
- [ ] Admin can create, view (without secret), rotate and revoke merchant credentials; the secret appears only in the create/rotate response and is stored hashed.
- [ ] Purchases use the merchant from the token; `merchantId` is no longer part of the purchase request; admin tokens get `403` on purchases.
- [ ] Transaction list and detail are limited to the token's merchant; another merchant's transaction returns `404`; admin sees all.
- [ ] Missing or invalid token → `401`; insufficient scope → `403`; health, token endpoint, discovery and docs stay anonymous.
- [ ] OpenIddict tables are in schema `identity`; migrations applied in Development.
- [ ] Scalar can authorize with client credentials and call protected endpoints.
- [ ] Vite dev proxy adds a merchant token when dev credentials are configured; the purchase page no longer has a Merchant ID field; nothing secret reaches the browser.
- [ ] Unit and integration tests (tokens obtained through the real `/connect/token`) cover the rules above; build, tests and format checks pass.

---

## 9. Resolved Questions (2026-12-29)

1. **Web app user login:** implemented later in a separate task (human users, authorization code + PKCE, likely ASP.NET Core Identity). Until then the web app works in development through the Vite dev proxy.
2. **Admin access:** one admin client from configuration.
