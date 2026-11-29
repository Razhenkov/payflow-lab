
# Implementation Notes — Task 001: Initial Backend Setup and Project Structure

**Status:** Completed
**Implemented against:** `implementation-plan.md` (this directory), including the approved decisions in its §0 (OpenAPI/Scalar, connection-string configuration).

---

## 1. Implementation Summary

Created the initial `.NET 10` Clean Architecture backend solution for PayFlow Lab: four source projects (`Domain`, `Application`, `Infrastructure`, `Api`) with the required dependency graph, two test projects, a Minimal API host with `GET /api/health`, native OpenAPI + Scalar documentation, PostgreSQL/EF Core wiring with fail-fast connection-string validation, a global exception handler, and backend setup documentation. No business entities or payment logic were introduced, per scope.

## 2. Files and Components Created

```
backend/PayFlowLab.slnx
backend/README.md

backend/src/PayFlowLab.Domain/PayFlowLab.Domain.csproj

backend/src/PayFlowLab.Application/PayFlowLab.Application.csproj
backend/src/PayFlowLab.Application/DependencyInjection.cs

backend/src/PayFlowLab.Infrastructure/PayFlowLab.Infrastructure.csproj
backend/src/PayFlowLab.Infrastructure/DependencyInjection.cs
backend/src/PayFlowLab.Infrastructure/Persistence/PayFlowLabDbContext.cs
backend/src/PayFlowLab.Infrastructure/Persistence/PayFlowLabDbContextFactory.cs

backend/src/PayFlowLab.Api/PayFlowLab.Api.csproj
backend/src/PayFlowLab.Api/Program.cs
backend/src/PayFlowLab.Api/appsettings.json          (modified — added ConnectionStrings:DefaultConnection)
backend/src/PayFlowLab.Api/appsettings.Development.json
backend/src/PayFlowLab.Api/Endpoints/HealthEndpoints.cs
backend/src/PayFlowLab.Api/Middleware/GlobalExceptionHandler.cs

backend/tests/PayFlowLab.UnitTests/PayFlowLab.UnitTests.csproj
backend/tests/PayFlowLab.UnitTests/Application/DependencyInjectionTests.cs

backend/tests/PayFlowLab.IntegrationTests/PayFlowLab.IntegrationTests.csproj
backend/tests/PayFlowLab.IntegrationTests/CustomWebApplicationFactory.cs
backend/tests/PayFlowLab.IntegrationTests/Endpoints/HealthEndpointsTests.cs

.env.example   (repository root — new)
```

Project reference graph matches the plan exactly: `Domain` ← `Application` ← `Infrastructure`; `Api` → `Application` + `Infrastructure`; `UnitTests` → `Application` + `Domain`; `IntegrationTests` → `Api`.

## 3. Resolved NuGet Package Versions

| Project | Package | Version |
|---|---|---|
| `PayFlowLab.Application` | `Microsoft.Extensions.DependencyInjection.Abstractions` | 10.0.0 |
| `PayFlowLab.Infrastructure` | `Npgsql.EntityFrameworkCore.PostgreSQL` | 10.0.4 |
| `PayFlowLab.Infrastructure` | `Microsoft.EntityFrameworkCore.Design` | 10.0.15 |
| `PayFlowLab.Api` | `Microsoft.AspNetCore.OpenApi` | 10.0.15 |
| `PayFlowLab.Api` | `Scalar.AspNetCore` | 3.3.0 |
| `PayFlowLab.UnitTests` | `Microsoft.Extensions.DependencyInjection` | 10.0.0 |
| `PayFlowLab.IntegrationTests` | `Microsoft.AspNetCore.Mvc.Testing` | 10.0.0 |

Test-tooling packages (`xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, `coverlet.collector`) are the versions the `dotnet new xunit` template pinned by default.

## 4. Technical Decisions / Deviations Made During Implementation

1. **Solution file format: `.slnx`.** `dotnet new sln` on this .NET 10 SDK defaults to the new XML `.slnx` format. `requirements.md §3` names `PayFlowLab.sln`; an initial pass regenerated the classic `.sln` to match that literally, but the user then explicitly requested using `.slnx` instead. The solution was regenerated a second time as `backend/PayFlowLab.slnx` (`dotnet new sln -n PayFlowLab --format slnx`, then re-adding all six projects), rebuilt, and retested — build and tests pass identically under either format.
2. **`Microsoft.Extensions.DependencyInjection.Abstractions` added to `Application`.** The plan noted this might be needed; the build confirmed it is — `IServiceCollection` is not available transitively from the bare class-library SDK.
3. **Package versions pinned explicitly.** `dotnet add package` without a version resolved to packages targeting `net11.0` (e.g. `Npgsql.EntityFrameworkCore.PostgreSQL 11.0.0`), which are incompatible with this solution's `net10.0` target. All EF Core/OpenAPI packages were pinned to their latest `10.0.x` releases instead. `Microsoft.AspNetCore.OpenApi` was bumped from `10.0.0` to `10.0.15` specifically because `10.0.0` pulled in `Microsoft.OpenApi 2.0.0`, which NuGet flags with a known high-severity advisory (GHSA-v5pm-xwqc-g5wc); `10.0.15` resolves `Microsoft.OpenApi 2.13.0` with no advisory.
4. **`PayFlowLab.Domain` and `Application/Abstractions`/`Common` folders.** Left with no placeholder files, per the plan — `Domain.csproj` has zero source files and still builds correctly as an empty class library.

## 5. Build and Test Results (actually executed)

```
dotnet build   → Build succeeded. 0 Warning(s), 0 Error(s).
dotnet test    → PayFlowLab.UnitTests: Passed — 1/1
                 PayFlowLab.IntegrationTests: Passed — 1/1
```

Manual verification (API run locally on `http://127.0.0.1:5298`, Development environment):

| Request | Result |
|---|---|
| `GET /api/health` | `200 OK`, body `{"status":"Healthy"}` |
| `GET /openapi/v1.json` | `200 OK` — valid OpenAPI 3.1.1 document; `/api/health` entry includes the `GetHealth` operation ID and its description, confirming endpoint metadata flows into the generated spec |
| `GET /scalar/v1` | `200 OK` — Scalar reference UI served |

No Swashbuckle/Swagger packages or `AddSwaggerGen`/`UseSwaggerUI` calls exist anywhere in the solution.

## 6. Known Limitations

- `PayFlowLabDbContext` has no `DbSet<T>` properties and no migrations exist yet — intentional, first entity/migration arrives with Task 002/003.
- No live PostgreSQL connectivity was exercised (by design — out of scope for this task); only DI registration and connection-string validation were verified.
- `docker-compose.yml` was not created — remains scheduled under Task 025, consistent with the approved plan.

## 7. Follow-up / Next Task

Per `requirements.md §13`, this foundation is ready for Task 002 — the first simulated purchase transaction workflow.
