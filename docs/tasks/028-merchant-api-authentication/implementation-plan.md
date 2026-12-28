
# Implementation Plan — Task 028: Merchant API Authentication (OpenIddict, JWT)

**Task ID:** 028
**Status:** Approved (2026-12-29)
**Depends on:** Task 005

---

## 1. Approach

Add an **Identity module** to the existing projects. OpenIddict runs as the authorization server (token endpoint) and as the token validator in the same API process. Merchant clients are OpenIddict applications linked to a merchant; transaction endpoints read the merchant from the token.

```
Merchant client ──client_credentials──▶ POST /connect/token  (OpenIddict server, Identity module)
                                          │  checks client + secret (hashed), merchant active (IMerchantDirectory)
                                          ▼
                                     JWT { sub, merchant_id, scope }  (15 min, signed, not encrypted)
Merchant client ──Bearer JWT──▶ /api/transactions/...  (OpenIddict validation → ICurrentClient → handlers)
```

---

## 2. Packages (need approval)

| Package | Project | Why |
|---|---|---|
| `OpenIddict.AspNetCore` | Infrastructure (or Api) | Server and validation handlers for ASP.NET Core |
| `OpenIddict.EntityFrameworkCore` | Infrastructure | Stores applications, scopes and tokens in PostgreSQL through EF Core |

Nothing else: no ASP.NET Core Identity, no `Microsoft.AspNetCore.Authentication.JwtBearer` (OpenIddict validation handles it).

---

## 3. Structure

```
PayFlowLab.Application/
  Common/Security/ICurrentClient.cs          MerchantId?, IsAdmin, ClientId     ← used by Transactions
  Identity/
    Contracts/                               (none needed by other modules yet)
    Abstractions/IMerchantCredentialStore.cs
    CreateMerchantCredentials/ GetMerchantCredentials/ RevokeMerchantCredentials/
PayFlowLab.Infrastructure/
  Identity/
    IdentityDbContext.cs                     schema "identity", UseOpenIddict()
    OpenIddictSetup.cs                       AddIdentityModule(): server + validation + EF stores
    OpenIddictMerchantCredentialStore.cs     IOpenIddictApplicationManager wrapper
    AdminClientSeeder.cs                     creates/updates the admin client from configuration
    IdentityOptions.cs                       AdminClient, AccessTokenLifetime, SigningCertificate
  Persistence/Migrations/Identity/           IdentityDbContext migrations
PayFlowLab.Api/
  Endpoints/TokenEndpoint.cs                 /connect/token passthrough handler
  Endpoints/MerchantCredentialEndpoints.cs
  Security/HttpContextCurrentClient.cs       ICurrentClient from claims
  Security/AuthorizationPolicies.cs          "transactions", "admin", "transactions-or-admin"
  OpenApi/ClientCredentialsSecurityTransformer.cs
```

---

## 4. OpenIddict Configuration (outline)

```csharp
services.AddOpenIddict()
    .AddCore(o => o.UseEntityFrameworkCore().UseDbContext<IdentityDbContext>())
    .AddServer(o =>
    {
        o.SetTokenEndpointUris("connect/token");
        o.AllowClientCredentialsFlow();
        o.RegisterScopes("transactions", "payflow.admin");
        o.SetAccessTokenLifetime(options.AccessTokenLifetime);   // default 15 min
        o.DisableAccessTokenEncryption();                         // plain signed JWT
        // Development: development certificates; otherwise: configured certificate (required)
        var aspNetCore = o.UseAspNetCore().EnableTokenEndpointPassthrough();
        if (env.IsDevelopment()) aspNetCore.DisableTransportSecurityRequirement();
    })
    .AddValidation(o => { o.UseLocalServer(); o.UseAspNetCore(); });
```

- Exact API names are checked against the pinned OpenIddict version when implementing.
- `IdentityDbContext` uses `HasDefaultSchema("identity")` and its own migrations history table in that schema.

### Token endpoint (passthrough)

1. `HttpContext.GetOpenIddictServerRequest()`; only `client_credentials`.
2. Load the application by client ID (OpenIddict has already validated the secret and the scope permissions).
3. If the client is a merchant client (`merchant_id` stored in the application's properties): `IMerchantDirectory.FindAsync`; missing or suspended → `Forbid` with `invalid_client`.
4. Build a `ClaimsIdentity`: `sub` = client ID, `merchant_id`, granted scopes; set claim destinations to the access token.
5. `SignIn` with the OpenIddict server scheme.

### Merchant credentials

- Create/rotate: if an application exists for the merchant, regenerate its secret (`IOpenIddictApplicationManager.UpdateAsync` with the new secret, which OpenIddict hashes); otherwise create a confidential application with client ID `mch_<random>`, permissions token endpoint + client credentials grant + scope `transactions`, and property `merchant_id`.
- Secrets: `RandomNumberGenerator.GetBytes(32)` → base64url. Returned once.
- Revoke: delete the application (and its tokens, if stored).
- Mapping merchant → application: application property `merchant_id`; lookup through the application manager (simulator volumes; no extra table).

### Admin client

`AdminClientSeeder` (hosted at start-up, after migrations) creates or updates the client from `Identity:AdminClient`; permission scope `payflow.admin` (and `transactions`). Missing configuration → logs a warning, and no admin client.

---

## 5. Authorization in Endpoints

- Policies check the `scope` claim (space-separated): `transactions`, `payflow.admin`.
- Transaction endpoints use `transactions-or-admin`; merchant endpoints use `admin`.
- Default fallback policy: **authenticated** (deny by default); health, token, discovery, OpenAPI and Scalar are explicitly `AllowAnonymous`.

### Transactions changes

| Use case | Change |
|---|---|
| CreatePurchase | Merchant ID comes only from `ICurrentClient.MerchantId`; `MerchantId` is removed from `CreatePurchaseRequest` and set on the command from the token. Admin token (no merchant) → `Error.Forbidden` → `403`. Then the Task 005 merchant checks. The idempotency fingerprint keeps using the merchant ID, now from the token. |
| ListTransactions | Merchant token → the `merchantId` filter is forced to the claim; an explicit filter for another merchant → `403` (makes mistakes visible instead of returning an empty list). Admin → unchanged. |
| GetTransactionById | Merchant token and the transaction belongs to another merchant → `404`. |

`ICurrentClient` is passed to handlers through DI; handlers stay free of ASP.NET and OpenIddict types.

---

## 6. OpenAPI / Scalar

- A document transformer adds the `oauth2` scheme (`clientCredentials`, token URL `/connect/token`, scopes) and an operation transformer adds `security` requirements per endpoint policy.
- Scalar is configured with the client credentials flow so "Authorize" works from the UI.

---

## 7. Frontend Dev Proxy

- `vite.config.ts`: if `PAYFLOW_DEV_CLIENT_ID` / `PAYFLOW_DEV_CLIENT_SECRET` (a merchant client's credentials) are set (loaded with `loadEnv(mode, cwd, '')`, so they're not exposed to browser code), a small token cache requests `/connect/token` from the proxy target and the proxy's `configure` hook sets `Authorization` on outgoing requests.
- `.env.example` documents the variables with placeholders; `describeError` gets a `401` message.
- Purchase page: remove the Merchant ID field, default and `merchantId` from the request type and form; show the merchant from the response in the result panel; update tests.
- Tests: unit test for the token cache helper (expiry handling) with mocked `fetch`.

---

## 8. Tests

| Level | Coverage |
|---|---|
| Unit | `HttpContextCurrentClient` claim parsing; purchase merchant resolution (from the claim; admin token → 403); list/get scoping; secret generator length/entropy format |
| Integration (Testcontainers, real token endpoint) | token success; wrong secret; unknown client; suspended merchant; disallowed scope; `401` without token / with expired or garbage token; `403` wrong scope, admin purchase and cross-merchant list filter; merchant isolation for list and get (`404`); admin sees all; credential create/rotate (old secret fails)/revoke; secret not returned by GET; `identity` schema exists |
| Existing tests | A test helper obtains an admin token and merchant tokens; existing transaction tests send tokens |
| Architecture | Transactions doesn't reference OpenIddict or Identity internals |

---

## 9. Configuration and Docker

- `appsettings.json`: `Identity:AccessTokenLifetime` (00:15:00); no secrets.
- `docker-compose.yml` / `.env.example`: `IDENTITY_ADMIN_CLIENT_ID`, `IDENTITY_ADMIN_CLIENT_SECRET` placeholders, mapped to `Identity__AdminClient__*`.
- Development certificates inside the container are regenerated when the container is recreated, so tokens issued before a rebuild stop validating. That's acceptable for development and documented.

---

## 10. Steps

1. Approve packages; add them.
2. `IdentityDbContext`, OpenIddict setup, migration (schema `identity`).
3. Token endpoint + admin client seeder; integration tests for tokens.
4. `ICurrentClient`, policies, fallback policy; protect endpoints.
5. Transactions changes (merchant resolution, scoping) + tests.
6. Credential management endpoints + tests.
7. OpenAPI/Scalar security scheme.
8. Vite dev proxy token injection; purchase page without Merchant ID; docs.
9. Build, tests, format; manual check with Scalar and the web app.
10. Implementation notes, README, registry.

---

## 11. Risks

| Risk | Mitigation |
|---|---|
| Breaking change: every API call now needs a token | Scalar authorize, dev proxy for the web app, README examples with token request; done in one PR with all tests updated |
| Secrets leaking into logs or the browser | No logging of headers or bodies on token routes; secrets only in non-`VITE_` env vars; tests assert GET credentials never returns a secret |
| Development certificate changes invalidate tokens | Short-lived tokens; clients re-request on `401`; documented |
| OpenIddict API differences between versions | Pin the version; check configuration against its docs when implementing |
| Two DbContexts and migration sets | Separate schemas and history tables; both applied at start-up in Development; documented in ADR-001 |
