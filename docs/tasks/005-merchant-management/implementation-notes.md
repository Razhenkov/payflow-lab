
# Implementation Notes — Task 005: Merchant Management (Merchants Module)

**Task ID:** 005
**Status:** In Review
**Implemented:** 2026-12-29
**Branch:** `feature/merchant-module` (from `main` after #11)

---

## 1. Summary

Merchants are now stored entities in their own module (ADR-001), and simulated purchases are accepted only for existing, active merchants.

- **Endpoints** under `/api/merchants`: create (server-generated UUIDv7 ID), get, list (cursor paging, newest first, `status` filter, `search` by part of the name or an exact GUID), update, suspend, activate (both idempotent). No delete.
- **Purchases:** an unknown merchant (including a non-GUID ID) or a suspended merchant → **422** `ValidationProblemDetails` with `errors.merchantId`. Replays of earlier purchases still return the original transaction (200) even after suspension.
- **Storage:** table `merchants.merchants` in its own schema; `xmin` concurrency token; no foreign key from `transactions`.
- **Module boundary:** Transactions uses only `IMerchantDirectory` (`Application/Merchants/Contracts`). Architecture tests enforce it.
- **Development seed:** `11111111-1111-7111-8111-111111111111` (Simulated Coffee Shop) and `22222222-2222-7222-8222-222222222222` (Simulated Bookstore).
- **Frontend:** the purchase page defaults to the seeded merchant and shows a 422 under the Merchant ID field.

---

## 2. Files

**Backend: new**
- Domain: `Merchants/Merchant.cs`, `Merchants/MerchantStatus.cs`
- Application:
  - `Merchants/Contracts/IMerchantDirectory.cs` (+ `MerchantSnapshot`), `Merchants/Abstractions/IMerchantRepository.cs`
  - `Merchants/MerchantDto.cs`, `MerchantDetails.cs` (+ validator), `MerchantErrors.cs`
  - `Merchants/{CreateMerchant,GetMerchant,UpdateMerchant,ChangeMerchantStatus,ListMerchants}/…`
  - `Common/TimeProviderExtensions.cs`
- Infrastructure: `Merchants/MerchantConfiguration.cs`, `EfMerchantRepository.cs`, `MerchantDirectory.cs`, `DevelopmentMerchantSeeder.cs`; migration `…_AddMerchantsModule`
- API: `Endpoints/MerchantEndpoints.cs`, `Endpoints/Contracts/MerchantRequests.cs`

**Backend: changed**
- `Domain/Transactions/Currency.cs` → **moved to `Domain/Common/Currency.cs`** (see §3.1); `using` added where it is used
- `Application/Common/Error.cs`: `ErrorType.Unprocessable`, `Error.Unprocessable(code, field, message)`
- `Application/Transactions/Abstractions/ITransactionRepository.cs`: `FindByIdempotencyKeyAsync` (was private in the EF repository)
- `Application/Transactions/CreatePurchase/CreatePurchaseHandler.cs`: merchant check; shared replay/conflict handling
- `Application/DependencyInjection.cs`, `Infrastructure/DependencyInjection.cs`, `Persistence/PayFlowLabDbContext.cs` (`DbSet<Merchant>`)
- `Api/Extensions/ErrorResultExtensions.cs` (422), `Api/Endpoints/TransactionEndpoints.cs` (422 metadata and description), `Api/Program.cs` (seeder, endpoints)
- `backend/README.md`: merchant endpoints, seeded IDs, example uses the seeded merchant

**Tests**
- New unit tests: `Domain/Merchants/MerchantTests.cs`, `Application/Merchants/MerchantHandlerTests.cs`, `Application/Merchants/ListMerchantsTests.cs`, `Architecture/ModuleBoundaryTests.cs`
- New test doubles: `InMemoryMerchantRepository`, `FakeMerchantDirectory`
- New integration tests: `Endpoints/MerchantEndpointsTests.cs`
- Changed: `CreatePurchaseHandlerTests` (6 merchant tests), `InMemoryTransactionRepository` (`FindByIdempotencyKeyAsync`, `All`), `TransactionEndpointsTests` (seeded merchant), `ListTransactionsEndpointTests` (creates its merchant per test)

**Frontend** (`frontend/payflowlab-web/src/features/transactions`)
- `utils/purchaseForm.ts`: `DEV_SEED_MERCHANT_ID` default
- `pages/SimulatePurchasePage.tsx`: 422 handled like 400; new test in `SimulatePurchasePage.test.tsx`

---

## 3. Decisions and Deviations from the Plan

1. **`Currency` moved to `Domain.Common`.** Merchants need a default currency, and `Currency` lived in `Domain.Transactions`. Using it from there would have made Merchants depend on Transactions internals, against ADR-001. It is a shared concept, so it now lives in `Domain.Common`. Only namespaces changed; no behaviour or database change (the migration snapshots store it as a string column).
2. **Replays after suspension.** `AddOrGetExistingAsync` combines the idempotency lookup and the insert, so the merchant check can't simply run "after the lookup". Instead: if the merchant check fails, the handler looks for an earlier purchase with the same key and replays it (or returns 409 for a different payload). The normal path still costs one merchant lookup and no extra transaction query.
3. **`IdentifierRules` was not moved.** Merchant IDs are GUIDs, so only Transactions uses the rule.
4. **Concurrent updates.** `xmin` detects concurrent changes to the same merchant; the API returns **409** `merchant_changed_concurrently`.
5. **Seeder is concurrency-safe.** Integration tests start several hosts in parallel against one database, which exposed a race (two seeders inserting the same merchant → primary key violation). Each merchant is now inserted separately and a primary-key conflict counts as "already seeded". This also covers two API instances starting at once.
6. **Search:** a GUID searches by exact ID; anything else is a case-insensitive `ILIKE` on the name, with `%`, `_` and `\` escaped so they match literally.

---

## 4. Verification

| Check | Result |
|---|---|
| `dotnet build PayFlowLab.slnx` | Succeeded, 0 warnings |
| `dotnet test` unit | **260 passed** (202 before; 58 new) |
| `dotnet test` integration (Testcontainers, PostgreSQL) | **68 passed**, three consecutive runs (53 before; 15 new) |
| `dotnet format --verify-no-changes` | Passed |
| Frontend `npm test` | **92 passed** (1 new) |
| Frontend `typecheck`, `lint`, `build` | Passed |

- `MigrationTests.Model_HasNoChangesMissingFromMigrations` passes, so the migration matches the model.
- The module boundary test was checked against a deliberate violation (a Merchants repository injected into the purchase handler): it failed as expected, then the change was reverted.

**Not verified manually against the running Docker environment.** The local containers are managed by Visual Studio's Compose project (`docker-compose.dcproj`), and rebuilding them from the terminal could break its debug session. To check manually, restart the Compose project from Visual Studio (the API applies the migration and seeds on start). Then in Scalar:
- create, list and suspend a merchant;
- purchase with `11111111-1111-7111-8111-111111111111` → 201;
- purchase with an unknown or suspended merchant → 422.

---

## 5. Known Limitations

- Merchant endpoints are open until Task 028 restricts them to the admin client.
- Existing local transactions with non-GUID merchant IDs (e.g. `MERCHANT_00001`) stay readable, but new purchases for them return 422.
- The `transactions` table is still in `public`; moving it to its own schema is a separate migration.
- No merchant screens yet (Task 019).
