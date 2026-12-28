
# Implementation Plan — Task 005: Merchant Management (Merchants Module)

**Task ID:** 005
**Status:** Approved (2026-12-29)

---

## 1. Approach

Keep the 4 existing projects and introduce **modules as top-level folders and namespaces** inside them (ADR-001). Merchants is the first real module; the existing Transactions code already sits in `Transactions/` folders and becomes the second.

```
PayFlowLab.Domain/
  Merchants/            Merchant, MerchantStatus, CountryCode            (new)
  Transactions/         (unchanged)
PayFlowLab.Application/
  Merchants/
    Contracts/          IMerchantDirectory, MerchantSnapshot  ← the ONLY public surface for other modules
    Abstractions/       IMerchantRepository                   (module-internal)
    CreateMerchant/ GetMerchant/ ListMerchants/ UpdateMerchant/ ChangeMerchantStatus/
  Transactions/         CreatePurchase uses IMerchantDirectory
PayFlowLab.Infrastructure/
  Merchants/            EfMerchantRepository, MerchantDirectory, MerchantConfiguration (schema "merchants"), DevelopmentMerchantSeeder
PayFlowLab.Api/
  Endpoints/MerchantEndpoints.cs, Endpoints/Contracts/Merchant*Request.cs
```

---

## 2. Module Contract

```csharp
namespace PayFlowLab.Application.Merchants.Contracts;

public interface IMerchantDirectory
{
    Task<MerchantSnapshot?> FindAsync(string merchantId, CancellationToken cancellationToken);
}

public sealed record MerchantSnapshot(Guid MerchantId, string Name, bool IsActive, string DefaultCurrency);
```

- `FindAsync` takes the string stored on transactions; a value that isn't a GUID returns `null` (unknown merchant).
- Read-only, minimal, no entity leakage. Task 028 (Identity) uses the same contract.
- Implemented in Infrastructure with a no-tracking projection.

---

## 3. Persistence

- **One `PayFlowLabDbContext`** for now (decision recorded in ADR-001). `MerchantConfiguration` maps to `ToTable("merchants", schema: "merchants")`, so the module owns its schema and its tables can move to a separate context later without data changes.
- Columns snake_case like `transactions`: `merchant_id uuid PK` (UUIDv7 from the domain, like transactions), `name varchar(100)`, `country_code char(2)`, `default_currency char(3)`, `merchant_category_code char(4) null`, `status varchar(16)`, `created_at_utc`, `updated_at_utc`, plus `xmin` as the optimistic concurrency token.
- Indexes: `(created_at_utc, merchant_id)` for cursor paging; `status`.
- Search uses `ILIKE` on `merchant_id` and `name` (fine at simulator volumes; a trigram index is not needed).
- Migration `AddMerchantsModule` creates the schema, table and indexes. No changes to `transactions`.

---

## 4. Purchase Flow Change

In `CreatePurchaseHandler`, after validation and the idempotency lookup and **before** creating the transaction:

```
merchant = await _merchantDirectory.FindAsync(command.MerchantId)
null      → Error.Unprocessable("merchantId", "Merchant 'X' does not exist.")
!IsActive → Error.Unprocessable("merchantId", "Merchant 'X' is suspended.")
```

- New `ErrorType.Unprocessable` → `422` `ValidationProblemDetails` in `ErrorResultExtensions` (keeps the field-keyed shape the frontend already maps).
- Endpoint metadata: `.ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity)`.

---

## 5. API Layer

- `MerchantEndpoints.MapMerchantEndpoints()` with a route group `/api/merchants` and `{merchantId:guid}` route constraints, tag "Merchants", OpenAPI summaries and descriptions (fictional data note).
- Request contracts: `CreateMerchantRequest`, `UpdateMerchantRequest`, `ListMerchantsRequest` (`[AsParameters]`).
- Responses: `MerchantDto` and `CursorPage<MerchantDto>` (reuses the existing `CursorPage<T>`; cursor encodes `createdAtUtc` + `merchantId`, versioned like `TransactionListCursor`).

---

## 6. Development Seed

`DevelopmentMerchantSeeder` runs after migrations, only in Development, and inserts `11111111-1111-7111-8111-111111111111` ("Simulated Coffee Shop", BG, EUR) and `22222222-2222-7222-8222-222222222222` ("Simulated Bookstore", DE, EUR) if missing. The fixed GUIDs are created through a domain factory overload used only by the seeder. Integration tests seed their own data.

---

## 7. Architecture Tests (no new package)

In `PayFlowLab.UnitTests/Architecture/ModuleBoundaryTests.cs`, using reflection over loaded types:

- No type in `*.Transactions.*` references a type in `*.Merchants.*` except `*.Merchants.Contracts.*`.
- The same rule in the other direction.
- `Domain` doesn't reference `Application`, `Infrastructure` or `Api` (already true; now enforced).

Implementation: inspect constructor parameters, fields, properties, method signatures and base types for each type. This catches dependency-injection and signature leaks, which is enough for this codebase. An IL-level package (e.g. NetArchTest) would need approval.

---

## 8. Tests

| Level | Coverage |
|---|---|
| Domain unit | Merchant creation rules, field validation, suspend/activate idempotency, `updatedAtUtc` changes |
| Application unit | Each handler: validation errors, 404, 409 duplicate; purchase: unknown → 422, suspended → 422, active → unchanged flow, replay still returns the original even if suspended |
| Integration (Testcontainers) | All endpoints over HTTP; schema `merchants` exists; cursor paging and search; purchase 422 cases end to end; seeder idempotent |
| Architecture | Module boundary tests (§7) |

Existing purchase integration tests must create their merchant first; a shared test helper seeds it.

---

## 9. Steps

1. ADR-001 (`docs/architecture/adr-001-modular-monolith.md`).
2. Domain: `Merchant`, `MerchantStatus`, rules + unit tests.
3. Application: contract, repository abstraction, use cases + unit tests; `ErrorType.Unprocessable`.
4. Infrastructure: configuration, repository, directory, migration, seeder.
5. API: endpoints and contracts; purchase 422 metadata.
6. Purchase handler change + tests; update existing integration tests to seed merchants.
7. Architecture tests.
8. `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes`; manual check in Scalar.
9. Frontend: default merchant ID → first seeded GUID; treat `422` like `400` in the purchase page error mapping.
10. Implementation notes; registry.

---

## 10. Frontend Impact

Two small changes in `features/transactions` so the purchase page keeps working:

- `utils/purchaseForm.ts`: default merchant ID `MERCHANT-001` → `11111111-1111-7111-8111-111111111111` (the seeded merchant).
- `pages/SimulatePurchasePage.tsx`: treat `422` like `400`, so "Merchant … does not exist / is suspended" appears under the Merchant ID field instead of a generic error.

Merchant screens are Task 019. Task 028 removes the Merchant ID field from the purchase page entirely.

---

## 11. Risks

| Risk | Mitigation |
|---|---|
| Existing local data references merchants that don't exist (`MERCHANT_00001`, …, not GUIDs) | No foreign key; old transactions stay readable; new purchases need a stored merchant. Seed covers the frontend defaults. |
| Existing tests and scripts use arbitrary merchant IDs | Shared test helper seeds merchants; README purchase example updated to the seeded merchant GUID. |
| Module rules erode over time | Architecture tests in CI. |
| One DbContext shared by modules | Separate schemas now; splitting the context later is mechanical. |
