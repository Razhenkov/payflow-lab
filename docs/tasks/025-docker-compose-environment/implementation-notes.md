
# Implementation Notes — Task 025: Docker Compose Development Environment

**Task ID:** 025
**Status:** Completed
**Implemented:** 2026-12-02
**Branch:** `feature/docker-compose-environment`

---

## 1. Summary

PostgreSQL and the API now run together from the repository-root `docker-compose.yml`. They can be started from the command line (`docker compose up -d --build`) or from Visual Studio (the **docker-compose** startup project, F5).

Compose builds the API's connection string from the `POSTGRES_*` values in `.env`, so the database password is defined **once**. No C# code changed.

---

## 2. Files

### Created
- `backend/src/PayFlowLab.Api/Dockerfile` — multi-stage build (`base`, `build`, `publish`, `final`) on `mcr.microsoft.com/dotnet/sdk:10.0` and `aspnet:10.0`. It runs as the non-root `app` user, on port 8080.
- `backend/.dockerignore` — excludes `bin/`, `obj/`, `tests/`, IDE files, `.env*` and `secrets.json` from the build context.
- `docker-compose.dcproj` (repository root) — Visual Studio container orchestration project:
  - service `api`, Linux containers,
  - opens `/scalar/v1` on F5.

### Modified
- `docker-compose.yml` — new `api` service:
  - builds from the Dockerfile and runs with `ASPNETCORE_ENVIRONMENT=Development`,
  - the connection string is built with `${POSTGRES_*:?}`, so missing values stop compose,
  - published on `${API_PORT:-8080}`,
  - `depends_on: postgres` (healthy),
  - the image is named `payflowlab-api`.
- `.env.example` — removed `ConnectionStrings__DefaultConnection`, so the password appears once. Added `API_PORT`.
- `backend/PayFlowLab.slnx` — includes `../docker-compose.dcproj`.
- `backend/src/PayFlowLab.Api/PayFlowLab.Api.csproj` — `DockerDefaultTargetOS` and `DockerComposeProjectPath` properties for Visual Studio. The `dotnet` CLI ignores them.
- `.github/workflows/dotnet-ci.yml` — new step "Build API Docker image".
- `backend/README.md`:
  - the local environment (Visual Studio F5 and command line),
  - running the API outside Docker.
  - Also removes the Task 003 instruction to use `dotnet user-secrets`: the API project has no `UserSecretsId`, so it would have failed.

No NuGet packages were added. No application code changed.

---

## 3. Technical Decisions

1. **No `docker-compose.override.yml`.** Compose loads it automatically on the command line too, and nothing needs overriding. One file keeps the two ways of starting identical.
2. **No `Microsoft.VisualStudio.Azure.Containers.Tools.Targets` package.** That package is for single-container launch profiles. With the approved "no new packages" constraint, Visual Studio support relies on the `.dcproj` (Docker SDK installed with Visual Studio's container tools) and the two csproj properties.
3. **HTTP only** inside the container (port 8080, the .NET image default). HTTPS and dev certificates in containers are out of scope.
4. **`.dcproj` in the solution without build exclusions.** The `dotnet` CLI skips this project type: restore and build ignore it, and `format` logs "Cannot open project … '.dcproj' is not associated with a language" and continues with exit code 0. Visual Studio builds it normally.
5. **API connects on the internal port.** The connection string uses `Host=postgres;Port=5432`. `POSTGRES_PORT` only changes the port published on the host.

---

## 4. Verification

| Check | Result |
|---|---|
| CI-equivalent commands on SDK **10.0.404** (temporary `global.json`, removed afterwards) | `restore`, `format --verify-no-changes`, `build -c Release` (0 warnings, 0 errors) and `test` all passed. **132** unit and **30** integration tests. |
| `format` diagnostic output | Only warning: the `.dcproj` cannot be opened (expected). |
| `docker-compose.dcproj` built with Visual Studio 2022 `MSBuild.exe` (Release) | Exit `0`. The Docker SDK built the `payflowlab-api` image. No containers or volumes were created. The `bin/` and `obj/` output at the repository root is git-ignored. |
| New CI step run locally (`docker build … .` from `backend/`) | Exit `0` |

Compose smoke test. It used a throwaway project name (`-p payflowlab-smoke`), test credentials passed as environment variables, and ports 5434/8085. The developer's own `.env` was not used.

- `docker compose config` was valid, and `up -d --build --wait` reported both containers healthy.
- The API log showed `Hosting environment: Development` and `Applying migration '20261130102617_InitialTransactions'`.
- `GET /api/health` returned `200` and `/scalar/v1` returned `200`.
- `POST` returned `201 Approved`, and `GET` on its `Location` returned `200`.
- The API process runs as user `app` (non-root).
- The API log contained neither the password nor the full test PAN.
- `docker compose up -d postgres` started only `payflowlab-postgres`.
- Everything was removed afterwards (`down -v`, test images deleted).

**Not verified by Claude:** pressing F5 in Visual Studio and debugging inside the container. This needs the IDE and must be checked by the developer.

---

## 5. Known Limitations

- **Port conflicts:** the containers have fixed names (`payflowlab-postgres`, `payflowlab-api`), so only one copy of the environment can run at a time.
- **Password visibility:** the API container receives the password as an environment variable, visible through `docker inspect`. Acceptable for local development only.
- **First build:** the first image build downloads the .NET SDK image, which takes a while.
- **Running outside Docker:** the connection string must still be set in the shell, because only compose reads `.env`.

---

## 6. Follow-up

- **Task 015+:** add the frontend service to `docker-compose.yml`.
- **Task 026:** container logging and monitoring.
