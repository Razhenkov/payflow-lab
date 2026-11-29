
# Implementation Plan — Task 001: Initial Backend Setup and Project Structure

**Task ID:** 001
**Status:** Completed — see `implementation-notes.md` for what was actually built and verified.
**Based on:** `requirements.md` (this directory), root `CLAUDE.md`, `backend/CLAUDE.md`, and the approved decisions in §0 below.

---

## 0. Approved Architectural Decisions

The following decisions were explicitly approved by the user on 2026-11-28 and are reflected throughout this plan. They supersede the corresponding open items raised in the original draft of this document (see the superseded items noted in §10).

### 0.1 OpenAPI and Scalar API documentation

- Use `Microsoft.AspNetCore.OpenApi` (`builder.Services.AddOpenApi()` / `app.MapOpenApi()`) for OpenAPI document generation.
- Use `Scalar.AspNetCore` (`app.MapScalarApiReference()`) for interactive API documentation.
- **Swashbuckle / Swagger UI must not be used.**
- Both endpoints are Development-only.
- Expected URLs: OpenAPI spec at `/openapi/v1.json`, Scalar reference UI at `/scalar/v1`.
- Configuration stays entirely inside `PayFlowLab.Api`.

### 0.2 Database connection string configuration

- Configuration key is `ConnectionStrings:DefaultConnection` (not `ConnectionStrings:Database` as in the original draft).
- Overridden via the standard ASP.NET Core double-underscore environment variable convention: `ConnectionStrings__DefaultConnection`.
- A non-secret placeholder lives in `appsettings.json`.
- A root `.env.example` entry documents the variable with a safe placeholder, kept compatible with the future Docker Compose setup (Task 025).
- `.env` itself must stay git-ignored (already true — see §6).
- Infrastructure must validate the connection string is present when registering the `DbContext` and fail fast with a clear error if it is missing — not silently pass `null` to Npgsql.

---

## 1. Overview and Objectives

This plan describes how to create the initial `.NET 10` backend solution for PayFlow Lab following Clean Architecture with a modular-monolith layout, as mandated by the root and backend `CLAUDE.md` files, `requirements.md`, and the decisions in §0.

Scope for this task is strictly foundational:

- Solution and four projects (`Api`, `Application`, `Domain`, `Infrastructure`) with correct project references.
- Two test projects (`UnitTests`, `IntegrationTests`).
- ASP.NET Core Minimal API host with a single `GET /api/health` endpoint.
- OpenAPI (native) + Scalar documentation available in Development.
- PostgreSQL + EF Core wired into Infrastructure, registered but not auto-migrating or gating health, with a validated connection string.
- Baseline logging and exception handling.
- Backend setup documentation, including a root `.env.example` entry for the connection string.

No business entities, merchants, terminals, cards, transactions, or acquirer logic are created in this task — that is explicitly out of scope per `requirements.md §10`.

### Repository inspection findings

- `backend/` currently contains only `CLAUDE.md`. No `.sln`, no `src/`, no `tests/` exist yet — this is a greenfield setup.
- No root `docker-compose.yml` or `.env.example` exist yet. Per the §0.2 decision, this task now creates a root `.env.example` (scoped to the `ConnectionStrings__DefaultConnection` placeholder only). `docker-compose.yml` itself remains out of scope — `docs/tasks/README.md` schedules it under **Task 025 — Docker Compose development environment**.
- `docs/tasks/README.md` previously listed Task 001 status as "Completed" despite the empty `backend/` directory; the user has since confirmed the task is actually **In Progress**, and the registry has been corrected to match (see §10, item 1).

---

## 2. Proposed Solution Structure

```text
backend/
│
├── PayFlowLab.slnx                        (XML solution format — see §10, item 9)
├── README.md                              (new — setup/run instructions)
│
├── src/
│   ├── PayFlowLab.Api/
│   │   ├── PayFlowLab.Api.csproj
│   │   ├── Program.cs
│   │   ├── appsettings.json
│   │   ├── appsettings.Development.json
│   │   ├── Properties/launchSettings.json
│   │   ├── Endpoints/
│   │   │   └── HealthEndpoints.cs
│   │   └── Middleware/
│   │       └── GlobalExceptionHandler.cs
│   │
│   ├── PayFlowLab.Application/
│   │   ├── PayFlowLab.Application.csproj
│   │   └── DependencyInjection.cs
│   │
│   ├── PayFlowLab.Domain/
│   │   └── PayFlowLab.Domain.csproj        (no source files yet — see §4.3)
│   │
│   └── PayFlowLab.Infrastructure/
│       ├── PayFlowLab.Infrastructure.csproj
│       ├── DependencyInjection.cs
│       └── Persistence/
│           ├── PayFlowLabDbContext.cs
│           └── PayFlowLabDbContextFactory.cs   (design-time factory for `dotnet ef`)
│
└── tests/
    ├── PayFlowLab.UnitTests/
    │   ├── PayFlowLab.UnitTests.csproj
    │   └── Application/
    │       └── DependencyInjectionTests.cs
    │
    └── PayFlowLab.IntegrationTests/
        ├── PayFlowLab.IntegrationTests.csproj
        ├── CustomWebApplicationFactory.cs
        └── Endpoints/
            └── HealthEndpointsTests.cs

(repository root)
└── .env.example                            (new — adds ConnectionStrings__DefaultConnection placeholder)
```

Notes on deviations from the folder list in `requirements.md §3`:

- `Endpoints/Extensions/Middleware/Configuration` were listed as subfolders of `Api`. This task only needs `Endpoints/` (health endpoint) and `Middleware/` (exception handler). `Extensions/` and `Configuration/` are not created now because there is nothing to put in them yet — OpenAPI/Scalar setup is a few lines directly in `Program.cs`. Creating empty folders with no content would violate "avoid unnecessary abstractions."
- `Application/Abstractions` and `Application/Common` are omitted for the same reason: no abstractions or shared helpers exist yet. `DependencyInjection.cs` alone satisfies the AC. These folders will be added in Task 002+ when the first use case needs an abstraction.

---

## 3. Architecture and Project Dependencies

Dependency graph (enforced via `dotnet add reference`):

```text
PayFlowLab.Domain            → (no project references)
PayFlowLab.Application       → PayFlowLab.Domain
PayFlowLab.Infrastructure    → PayFlowLab.Application, PayFlowLab.Domain
PayFlowLab.Api               → PayFlowLab.Application, PayFlowLab.Infrastructure

PayFlowLab.UnitTests         → PayFlowLab.Application, PayFlowLab.Domain
PayFlowLab.IntegrationTests  → PayFlowLab.Api
```

This matches `requirements.md §4` exactly:
- API depends on Application and Infrastructure.
- Application depends on Domain.
- Infrastructure depends on Application and Domain.
- Domain has no dependencies on other PayFlow Lab projects.

`PayFlowLab.Api` only references `Infrastructure` for composition at startup (`AddInfrastructure`) — it must not reference `Microsoft.EntityFrameworkCore` directly or touch `DbContext` in endpoint code, per `backend/CLAUDE.md §2 (API Layer)` and `§269-320 (API Architecture rules)`.

All projects target `net10.0`, with `<Nullable>enable</Nullable>` and `<ImplicitUsings>enable</ImplicitUsings>`, consistent with backend `CLAUDE.md §3`.

---

## 4. Required NuGet Packages

| Project | Package | Purpose |
|---|---|---|
| `PayFlowLab.Domain` | *(none)* | Must stay framework-independent. |
| `PayFlowLab.Application` | *(none beyond BCL/SDK)* | `Microsoft.Extensions.DependencyInjection.Abstractions` is transitively available from the SDK; add explicitly only if the compiler can't resolve `IServiceCollection` without it. |
| `PayFlowLab.Infrastructure` | `Npgsql.EntityFrameworkCore.PostgreSQL` | PostgreSQL provider for EF Core. |
| | `Microsoft.EntityFrameworkCore.Design` | Enables `dotnet ef migrations` tooling (PrivateAssets=all). |
| `PayFlowLab.Api` | `Microsoft.AspNetCore.OpenApi` | Built-in OpenAPI document generation — `AddOpenApi()` / `MapOpenApi()`. Approved decision, §0.1. |
| | `Scalar.AspNetCore` | Interactive API documentation UI — `MapScalarApiReference()`. Replaces Swashbuckle/Swagger UI entirely. Approved decision, §0.1. |
| `PayFlowLab.UnitTests` | `Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio`, `coverlet.collector` | Standard xUnit test tooling. |
| `PayFlowLab.IntegrationTests` | same as above, plus `Microsoft.AspNetCore.Mvc.Testing` | Provides `WebApplicationFactory<T>` for in-memory API hosting in tests. |

`Swashbuckle.AspNetCore` and any Swagger UI package are explicitly **not** used, per §0.1.

Exact package versions are not pinned in this document — at implementation time, resolve the latest stable versions compatible with `net10.0` and record the resolved versions in `implementation-notes.md`. No package beyond this table will be introduced without flagging it first, per root `CLAUDE.md §3`.

---

## 5. Implementation Steps (execution order)

**Pre-check**
0. Run `dotnet --list-sdks` to confirm a .NET 10 SDK is actually installed before generating any project. Stop and report back if it is missing rather than assuming.

**Solution & projects**
1. `dotnet new sln -n PayFlowLab --format slnx` in `backend/`, producing `PayFlowLab.slnx` (see §10, item 9).
2. Create `PayFlowLab.Domain` as a class library in `src/`; delete the generated default class file.
3. Create `PayFlowLab.Application` as a class library in `src/`; delete default class file; add project reference to `Domain`.
4. Create `PayFlowLab.Infrastructure` as a class library in `src/`; delete default class file; add project references to `Application` and `Domain`; add `Npgsql.EntityFrameworkCore.PostgreSQL` and `Microsoft.EntityFrameworkCore.Design` packages.
5. Create `PayFlowLab.Api` using the empty ASP.NET Core web template (`dotnet new web`, **not** `webapi` with controllers, to avoid pulling in MVC/controller scaffolding); add project references to `Application` and `Infrastructure`; add `Microsoft.AspNetCore.OpenApi` and `Scalar.AspNetCore` packages (§0.1).
6. Create `PayFlowLab.UnitTests` (`dotnet new xunit`) in `tests/`; add references to `Application` and `Domain`.
7. Create `PayFlowLab.IntegrationTests` (`dotnet new xunit`) in `tests/`; add reference to `Api`; add `Microsoft.AspNetCore.Mvc.Testing`.
8. `dotnet sln add` all six `.csproj` files.

**Domain**
9. Leave `PayFlowLab.Domain` with only its `.csproj` — no placeholder entities, per `requirements.md §4.3` ("Do not create unnecessary placeholder domain entities").

**Application**
10. Implement `DependencyInjection.cs`:
    ```csharp
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            return services;
        }
    }
    ```
    Intentionally empty body for now — there are no application services to register yet; the extension method exists so `Program.cs` already calls the correct composition pattern that later tasks will fill in.

**Infrastructure**
11. Implement `Persistence/PayFlowLabDbContext.cs` — a `DbContext` subclass with a constructor accepting `DbContextOptions<PayFlowLabDbContext>`, no `DbSet<T>` properties yet (no entities exist).
12. Implement `Persistence/PayFlowLabDbContextFactory.cs` — an `IDesignTimeDbContextFactory<PayFlowLabDbContext>` so `dotnet ef` commands work without starting the full host. It reads the connection string from the `ConnectionStrings__DefaultConnection` environment variable with a safe local fallback, never a hardcoded real credential.
13. Implement `DependencyInjection.cs` with explicit validation per §0.2:
    ```csharp
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Connection string 'DefaultConnection' is not configured. " +
                    "Set it via appsettings or the ConnectionStrings__DefaultConnection environment variable.");
            }

            services.AddDbContext<PayFlowLabDbContext>(options =>
                options.UseNpgsql(connectionString));

            return services;
        }
    }
    ```
    No `EnsureCreated()` / `Database.Migrate()` call here or in `Program.cs` — schema creation must stay an explicit, separate operation, per `backend/CLAUDE.md §4`.

**Api**
14. `appsettings.json`: non-sensitive defaults only, including the exact placeholder agreed in §0.2:
    ```json
    {
      "ConnectionStrings": {
        "DefaultConnection": "Host=localhost;Port=5432;Database=payflowlab;Username=postgres;Password=CHANGE_ME"
      }
    }
    ```
    plus a `Logging` section with sane default levels.
15. `appsettings.Development.json`: Development-specific overrides only (e.g. more verbose logging). Do not put a real/working credential here either — local developers supply their own via the `ConnectionStrings__DefaultConnection` environment variable or user-secrets, documented in the new `backend/README.md`.
16. Create root `.env.example` (new file, per §0.2) with a safe placeholder entry:
    ```text
    ConnectionStrings__DefaultConnection=Host=localhost;Port=5432;Database=payflowlab;Username=postgres;Password=CHANGE_ME
    ```
    Confirm `.env` is listed in `.gitignore` (it already is — see §6) so a developer's real local `.env` is never committed.
17. `Endpoints/HealthEndpoints.cs`:
    ```csharp
    public static class HealthEndpoints
    {
        public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
        {
            app.MapGet("/api/health", () => Results.Ok(new { status = "Healthy" }))
               .WithName("GetHealth")
               .WithDescription("Returns the liveness status of the API. Does not check database connectivity.");

            return app;
        }
    }
    ```
    No DB check — matches the explicit requirement that the health endpoint must not depend on database connectivity. `WithName`/`WithDescription` ensure the endpoint carries metadata into the generated OpenAPI document, per §0.1's "endpoint metadata and descriptions are reflected in the generated OpenAPI document" requirement.
18. `Middleware/GlobalExceptionHandler.cs`: implements `IExceptionHandler` (ASP.NET Core 8+ pattern), logs the exception, and writes a `ProblemDetails` response — with stack trace/details included only when `IHostEnvironment.IsDevelopment()` is true.
19. `Program.cs`: wire everything —
    - `builder.Services.AddApplication();`
    - `builder.Services.AddInfrastructure(builder.Configuration);`
    - `builder.Services.AddExceptionHandler<GlobalExceptionHandler>(); builder.Services.AddProblemDetails();`
    - `builder.Services.AddOpenApi();`
    - `app.UseExceptionHandler();`
    - ```csharp
      if (app.Environment.IsDevelopment())
      {
          app.MapOpenApi();            // -> /openapi/v1.json
          app.MapScalarApiReference(); // -> /scalar/v1
      }
      ```
    - `app.MapHealthEndpoints();`
    - Append `public partial class Program { }` after the top-level statements so `WebApplicationFactory<Program>` in the integration test project can see the entry point (top-level `Program` is `internal` by default).

**Tests**
20. `PayFlowLab.UnitTests/Application/DependencyInjectionTests.cs`: a real (non-trivial) assertion that `AddApplication()` returns the same `IServiceCollection` it was given (fluent-registration contract), establishing the convention future tests will extend — not a placeholder `Assert.True(true)`.
21. `PayFlowLab.IntegrationTests/CustomWebApplicationFactory.cs`: a `WebApplicationFactory<Program>` subclass that overrides configuration to force a syntactically valid but unreachable `ConnectionStrings:DefaultConnection` value, so the test run is hermetic and never depends on a developer's local PostgreSQL state (the app never connects at startup, but this removes any accidental dependency if that ever changes, and keeps the required-connection-string validation in step 13 satisfied during tests).
22. `PayFlowLab.IntegrationTests/Endpoints/HealthEndpointsTests.cs`: boots the factory, calls `GET /api/health`, asserts `200 OK` and that the JSON body's `status` field equals `"Healthy"`.

**Documentation & verification**
23. Write `backend/README.md`: prerequisites (.NET 10 SDK, PostgreSQL optional for this task), how to set `ConnectionStrings__DefaultConnection` (env var or `.env` copied from the new root `.env.example`), how to run (`dotnet run --project src/PayFlowLab.Api`), how to reach `/api/health`, `/openapi/v1.json`, and `/scalar/v1`, how to run tests (`dotnet test`).
24. `dotnet build` the solution — fix any errors introduced.
25. `dotnet test` the solution — fix any failures introduced.
26. Manually start the API and verify `GET /api/health`, `/openapi/v1.json`, and the Scalar UI at `/scalar/v1` respond as expected.
27. Report changed/created files and actual build/test results (not claimed).

---

## 6. Database and Configuration Setup

- **Provider:** Npgsql via `Npgsql.EntityFrameworkCore.PostgreSQL`, registered exclusively inside `PayFlowLab.Infrastructure.DependencyInjection.AddInfrastructure`. Nothing outside Infrastructure references Npgsql types.
- **Configuration key:** `ConnectionStrings:DefaultConnection`, read via `IConfiguration.GetConnectionString("DefaultConnection")` (§0.2). This is the standard ASP.NET Core convention and keeps the door open for `AddDbContext` overloads or health-check libraries that look for connection strings by this well-known key.
- **Environment override:** `ConnectionStrings__DefaultConnection` (double underscore = configuration-hierarchy separator), so real local/CI/production values never need to be committed — only a clearly-fake placeholder (`Password=CHANGE_ME`) lives in `appsettings.json`.
- **Fail-fast validation:** `AddInfrastructure` throws an `InvalidOperationException` with a clear message if the connection string resolves to null/empty, rather than letting Npgsql fail later with a less obvious error. This runs at service-registration time (app startup), not per-request.
- **`.env.example` / `.env`:** a root `.env.example` now documents `ConnectionStrings__DefaultConnection` with the same placeholder value as `appsettings.json`. `.gitignore` already excludes `.env` (confirmed present: `# dotenv environment variables file` / `.env`), so a developer's real local file is never at risk of being committed.
- **Docker Compose compatibility:** the env-var name and value shape are chosen so Task 025 can plug the same `ConnectionStrings__DefaultConnection` key directly into a compose `environment:` block (or an `.env` file consumed by compose) without renaming anything later.
- **No automatic schema creation:** `AddInfrastructure` only calls `AddDbContext`; nothing calls `Database.Migrate()` or `EnsureCreated()`. Applying migrations is a deliberate, separate step (e.g. `dotnet ef database update`), to be exercised starting in Task 002/003 once entities exist.
- **Migrations tooling:** `Microsoft.EntityFrameworkCore.Design` lives in `Infrastructure` (where the `DbContext` lives) together with `PayFlowLabDbContextFactory` (an `IDesignTimeDbContextFactory<PayFlowLabDbContext>`), so `dotnet ef migrations add ...` works from the Infrastructure project directory without needing the full Api host or a live database. No migration is generated in this task since there are no entities yet — `requirements.md §5` explicitly says no business tables are needed yet.

---

## 7. API and Middleware Configuration

- **Minimal APIs only.** No `AddControllers()` / `MapControllers()` anywhere; `dotnet new web` (not `webapi`) avoids pulling in MVC scaffolding by default.
- **Endpoint organization.** One extension method per feature area, mapped from `Program.cs` via `app.MapHealthEndpoints()`. Future features (merchants, transactions, …) will each get their own `*Endpoints.cs` class under `Endpoints/`, per `backend/CLAUDE.md §269-320`.
- **OpenAPI / Scalar (per §0.1).** `builder.Services.AddOpenApi()` registers the native OpenAPI generator; `app.MapOpenApi()` and `app.MapScalarApiReference()` are both mapped only `if (app.Environment.IsDevelopment())`. Default route patterns (`/openapi/v1.json` for the spec, `/scalar/v1` for the Scalar UI) match the expected development URLs without extra route configuration. Endpoint-level `.WithName()` / `.WithDescription()` calls (see step 17) ensure the generated document carries real metadata rather than bare auto-generated names. No Swashbuckle, no `AddSwaggerGen`, no `UseSwaggerUI` anywhere in the codebase.
- **Exception handling.** `IExceptionHandler`-based global handler + `AddProblemDetails()` gives RFC 7807 `ProblemDetails` responses for unhandled exceptions, with environment-aware detail level (stack trace only in Development). No bespoke middleware class is needed beyond this single handler.
- **Logging.** Default `Microsoft.Extensions.Logging` console provider, configured purely through the `Logging` section of `appsettings*.json`. No external logging framework (e.g. Serilog) is introduced in this task — that is reserved for Task 026 ("Logging and monitoring") unless the user explicitly approves bringing it in earlier.
- **Testability hook.** `public partial class Program { }` appended after the top-level statements in `Program.cs`, the standard minimal-API pattern required for `WebApplicationFactory<Program>` to work from the integration test project.

---

## 8. Testing Strategy

| Project | References | What it verifies in this task |
|---|---|---|
| `PayFlowLab.UnitTests` | `Application`, `Domain` | The project builds and runs under xUnit; `AddApplication()` follows the correct fluent-registration contract. Establishes the folder convention (`<Layer>/<Feature>Tests.cs`) for future Domain/Application tests. |
| `PayFlowLab.IntegrationTests` | `Api` (via `WebApplicationFactory<Program>`) | The API host starts successfully end-to-end (DI graph resolves, including `AddInfrastructure`'s connection-string validation, without a live database); `GET /api/health` returns `200 OK` with `{ "status": "Healthy" }`. |

- Integration tests must not require a developer's local PostgreSQL instance to be running — satisfied structurally, since nothing in the startup path opens a real database connection, reinforced defensively by `CustomWebApplicationFactory` injecting a syntactically valid but unreachable `ConnectionStrings:DefaultConnection` value during tests (this also exercises the "connection string is configured" validation path without needing a real database).
- No Testcontainers, in-memory EF provider, or other new test dependency is introduced in this task — the existing design (no DB touch at startup/health-check time) makes that unnecessary for now. Revisit when Task 002/003 add real persistence-backed behavior that integration tests need to exercise against a real database.
- All tests must be deterministic — no reliance on wall-clock time, network access, or external services.

---

## 9. Acceptance Criteria Mapping

| Acceptance Criterion (`requirements.md §11`) | Satisfied by |
|---|---|
| .NET 10 solution created successfully | Steps 1–8 |
| All four backend projects exist | Steps 2–5 |
| Unit and integration test projects exist | Steps 6–7 |
| Project references follow Clean Architecture dependency rules | §3, steps 3–7 |
| ASP.NET Core Minimal APIs configured | Step 5 (`dotnet new web`), step 17, 19 |
| No MVC controllers introduced | Step 5 uses `web` template, not `webapi`; no `AddControllers()` anywhere |
| API exposes `GET /api/health` | Step 17 |
| OpenAPI documentation available in development | Step 19 — native `AddOpenApi()`/`MapOpenApi()` + `MapScalarApiReference()`, Development-gated (§0.1, §7) |
| Application DI configured | Step 10 |
| Infrastructure DI configured | Step 13 |
| PostgreSQL and EF Core configured | Steps 11–13, §6 |
| Database credentials not committed | Steps 14, 16, §6 ("Configuration key" / "`.env.example` / `.env`") |
| Basic logging and exception handling configured | Step 18, §7 |
| Unit tests execute successfully | Step 20, verified at step 25 |
| Integration tests execute successfully | Steps 21–22, verified at step 25 |
| Entire solution builds without errors | Step 24 |
| Backend can be started locally using documented instructions | Step 23, verified at step 26 |

---

## 10. Potential Risks / Architectural Considerations / Open Conflicts

1. **Task status discrepancy — resolved.** `docs/tasks/README.md` previously listed Task 001 as `Completed` despite no backend source existing. The user has confirmed the task is actually **In Progress**; the registry has been corrected to match.
2. **Docker Compose scope — partially resolved.** Per §0.2, this task now creates a root `.env.example` (connection-string placeholder only). `docker-compose.yml` itself remains out of scope and stays scheduled under Task 025.
3. **.NET 10 SDK availability.** Not yet verified on this machine. Must be checked (`dotnet --list-sdks`) before generating projects; if absent, implementation cannot proceed until resolved with the user.
4. **OpenAPI/Scalar — resolved, superseding the original Swashbuckle proposal.** Per §0.1, use `Microsoft.AspNetCore.OpenApi` + `Scalar.AspNetCore` exclusively; Swashbuckle/Swagger UI must not be introduced anywhere in this or future tasks unless this decision is revisited.
5. **Connection-string key/convention — resolved, superseding the original `ConnectionStrings:Database` proposal.** Per §0.2, the key is `ConnectionStrings:DefaultConnection`, overridden via `ConnectionStrings__DefaultConnection`, documented in a new root `.env.example`, and validated fail-fast in `AddInfrastructure`.
6. **Empty `DbContext` / no migration generated yet.** `PayFlowLabDbContext` will have zero `DbSet<T>` properties. This is intentional per `requirements.md §5`, but means `dotnet ef migrations add` is not run in this task — only the tooling/wiring is prepared. First real migration arrives with the first entity (Task 002/003 territory).
7. **Minimal-API testability trick.** The `public partial class Program { }` append is a well-known but easy-to-forget pattern; calling it out explicitly so it isn't lost during implementation or a future refactor.
8. **`Scalar.AspNetCore` version compatibility.** Verify at implementation time that the latest stable `Scalar.AspNetCore` release fully supports `net10.0` and the native `Microsoft.AspNetCore.OpenApi` package version resolved for this solution; record the resolved versions in `implementation-notes.md`.
9. **Solution file format — `.slnx`, by explicit decision.** `requirements.md §3` names `PayFlowLab.sln`. `dotnet new sln` on this .NET 10 SDK defaults to the newer XML `.slnx` format; an earlier pass of this task generated the classic `.sln` to match the written requirement literally, but the user has since explicitly chosen to use `.slnx` instead. The solution now ships as `PayFlowLab.slnx`. Functionally equivalent to `.sln` for `dotnet build`/`test`/`sln add` and for Visual Studio/Rider — this is a format choice, not an architectural one. `requirements.md` itself is left as written (historical record of the original ask); this plan and `implementation-notes.md` are the authoritative source for the as-built file name.
