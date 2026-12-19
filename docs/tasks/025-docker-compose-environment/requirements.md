
# Task 025 – Docker Compose Development Environment

**Task ID:** 025  
**Status:** Completed  
**Priority:** High  
**Area:** Infrastructure / Developer Experience  
**Type:** Feature / Tooling

---

## 1. Objective

Run the whole local backend environment (PostgreSQL and the API) with Docker Compose, started **either** from the command line **or** from Visual Studio (F5, with the debugger attached to the API in its container).

The database password must be defined **once**, in the repository-root `.env`. Compose builds the API's connection string from it, so no C# code is needed for that.

Background: after Task 003, the password had to be written twice in `.env`: in `POSTGRES_PASSWORD` for compose, and inside `ConnectionStrings__DefaultConnection` for the API. A code-based fix (a `.env` loader in the API) was rejected during the Task 003 review as unnecessary complexity.

---

## 2. Approved Scope Decisions (2026-12-02)

| Topic | Decision |
|---|---|
| Branch | `feature/docker-compose-environment`, from `main` (Task 003 merged in #5). |
| Approach | The API runs as a compose service. Compose interpolates `POSTGRES_*` from `.env` into `ConnectionStrings__DefaultConnection`. No application code changes. |
| Visual Studio | A `docker-compose.dcproj` (Visual Studio container orchestration) makes "docker-compose" a startup target. |
| Frontend | Out of scope. The frontend does not exist yet (Task 015). |

---

## 3. Functional Requirements

### 3.1 Compose services
- `postgres`: unchanged from Task 003.
- `api`:
  - built from a Dockerfile in the API project,
  - runs in `Development`, so migrations are applied at startup and OpenAPI/Scalar are available,
  - listens on HTTP port 8080 inside the container, published on `API_PORT` (default `8080`),
  - starts only after `postgres` reports healthy.
- The API connects to `postgres` over the compose network (`Host=postgres;Port=5432`).

### 3.2 Configuration
- `.env` contains only `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_PORT` and the optional `API_PORT`.
- The password appears once.
- Missing required values stop `docker compose` with a clear message, using the existing `${VAR:?}` behaviour.

### 3.3 Visual Studio
- Selecting the **docker-compose** project and pressing F5:
  - builds the API image,
  - starts `postgres` and `api`,
  - attaches the debugger to the API,
  - opens Scalar (`/scalar/v1`) in the browser.

### 3.4 Command line
- `docker compose up -d --build` starts the full environment.
- `docker compose up -d postgres` still starts only the database, for running the API natively.

---

## 4. Technical Constraints

- No new NuGet packages and no application code changes.
- Official Microsoft images only: `mcr.microsoft.com/dotnet/sdk:10.0` and `mcr.microsoft.com/dotnet/aspnet:10.0`.
- The container runs as the non-root `app` user that those images provide.
- The CI workflow (`dotnet restore/format/build/test` on Linux) must keep passing with the `.dcproj` in the solution.
- No secrets are committed. `.env` stays git-ignored.

---

## 5. Out of Scope

- Frontend container (Task 015+)
- HTTPS inside the container (local HTTP only)
- Production images, registries and deployment
- Hot reload inside the container

---

## 6. Acceptance Criteria

- [ ] `docker compose up -d --build` starts `postgres` and `api`. `GET http://localhost:8080/api/health` returns `200`, and a purchase can be created and read back.
- [ ] The password is defined only once, in `.env`. `.env.example` has no connection string.
- [ ] Visual Studio shows a **docker-compose** startup project. It builds with Visual Studio's MSBuild.
- [ ] `docker compose up -d postgres` still works for running the API outside Docker.
- [ ] CI-equivalent commands (`dotnet restore`, `format --verify-no-changes`, `build -c Release`, `test`) pass with the `.dcproj` in the solution.
- [ ] README documents both ways of running the API.
