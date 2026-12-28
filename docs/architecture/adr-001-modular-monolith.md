
# ADR-001: Modular Monolith with Clean Architecture Inside Modules

**Status:** Accepted (2026-12-29, with Task 005)
**Date:** 2026-12-29

## Context

PayFlow Lab must be a modular monolith with Clean Architecture (root `CLAUDE.md`). Until Task 004 the backend had one business area (Transactions), organised as 4 layer projects (`Domain` ← `Application` ← `Infrastructure` ← `Api`) with feature folders. Task 005 (Merchants) and Task 028 (Identity) add business areas that must not become entangled with Transactions.

## Decision

1. **One deployable, one database.** No microservices.
2. **Modules are business areas**: `Transactions`, `Merchants`, `Identity`; later `Terminals`/`Cards` (may join Merchants) and `Acquiring` (profiles, scenarios, simulator).
3. **Modules are folders and namespaces inside the existing 4 projects** (`PayFlowLab.Domain/Merchants`, `PayFlowLab.Application/Merchants`, …). Separate projects per module are a later option if boundaries prove leaky.
4. **Each module exposes a small public contract** in `PayFlowLab.Application/<Module>/Contracts/` (read-only interfaces and DTOs). Other modules use only that, never another module's entities, repositories, handlers or tables.
5. **Each module owns its data in its own PostgreSQL schema** (`merchants`, `identity`, …). No cross-module foreign keys or joins; modules reference each other by ID. The existing `transactions` table stays in `public` until a later migration moves it.
6. **DbContexts:** modules share `PayFlowLabDbContext`, each with its own schema, unless a module uses third-party entities. Identity (OpenIddict) gets its own `IdentityDbContext`.
7. **Clean Architecture inside modules where it pays off** (Transactions, Acquiring). Simple CRUD modules may stay thin, but keep the same layer projects.
8. **Shared code** lives in `Common` namespaces (`Result`, `Error`, `CursorPage`, `ICurrentClient`) and must not depend on any module.
9. **Boundaries are enforced** by architecture tests in `PayFlowLab.UnitTests/Architecture` (reflection-based; no new package).

## Consequences

- Business areas can evolve independently, and a module could later be extracted (own project or service) without rewriting others.
- Cross-module reads go through contracts; data needed together is fetched by ID rather than joined.
- Slightly more code at boundaries (contracts and snapshots instead of shared entities).
- Architecture tests must be kept up to date when modules are added.
