
# Implementation Plan — Task 025: Docker Compose Development Environment

**Task ID:** 025
**Status:** Approved (2026-12-02), implemented

---

## 1. Files

| File | Change |
|---|---|
| `backend/src/PayFlowLab.Api/Dockerfile` | **New.** Multi-stage build using the standard Visual Studio stage names (`base`, `build`, `publish`, `final`), so Visual Studio's fast debugging mode works. |
| `backend/.dockerignore` | **New.** Excludes `bin/`, `obj/`, `tests/`, `.vs/` and `*.user` from the build context. |
| `docker-compose.yml` | Adds the `api` service. |
| `docker-compose.dcproj` | **New** (repository root, next to `docker-compose.yml`). The Visual Studio container orchestration project. |
| `backend/PayFlowLab.slnx` | Adds `../docker-compose.dcproj`. |
| `.env.example` | Removes the connection-string line. Adds an optional `API_PORT`. |
| `backend/README.md` | Documents running via compose (CLI and Visual Studio) and natively. |
| `.github/workflows/dotnet-ci.yml` | Adds a `docker build` step for the API image, so a broken Dockerfile fails CI. |

No C# changes.

---

## 2. Dockerfile (outline)

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
# Copy the project files first so the restore layer is cached across code changes.
COPY src/PayFlowLab.Api/PayFlowLab.Api.csproj src/PayFlowLab.Api/
COPY src/PayFlowLab.Application/PayFlowLab.Application.csproj src/PayFlowLab.Application/
COPY src/PayFlowLab.Domain/PayFlowLab.Domain.csproj src/PayFlowLab.Domain/
COPY src/PayFlowLab.Infrastructure/PayFlowLab.Infrastructure.csproj src/PayFlowLab.Infrastructure/
RUN dotnet restore src/PayFlowLab.Api/PayFlowLab.Api.csproj
COPY src/ src/
RUN dotnet build src/PayFlowLab.Api/PayFlowLab.Api.csproj -c $BUILD_CONFIGURATION --no-restore

FROM build AS publish
RUN dotnet publish src/PayFlowLab.Api/PayFlowLab.Api.csproj -c $BUILD_CONFIGURATION --no-restore -o /app/publish /p:UseAppHost=false

FROM base AS final
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "PayFlowLab.Api.dll"]
```

The build context is `backend/`.

---

## 3. Compose `api` service (outline)

```yaml
api:
  build:
    context: ./backend
    dockerfile: src/PayFlowLab.Api/Dockerfile
  container_name: payflowlab-api
  environment:
    ASPNETCORE_ENVIRONMENT: Development
    ConnectionStrings__DefaultConnection: "Host=postgres;Port=5432;Database=${POSTGRES_DB:?…};Username=${POSTGRES_USER:?…};Password=${POSTGRES_PASSWORD:?…}"
  ports:
    - "${API_PORT:-8080}:8080"
  depends_on:
    postgres:
      condition: service_healthy
```

The API image uses port 8080 inside the container by default. `POSTGRES_PORT` only affects the port published on the host; the API always uses the internal `5432`.

---

## 4. Visual Studio

`docker-compose.dcproj` settings:
- `DockerTargetOS=Linux`, `DockerServiceName=api`.
- `DockerLaunchAction=LaunchBrowser` opening `{Scheme}://localhost:{ServicePort}/scalar/v1`.
- It lists `docker-compose.yml` and `.env.example` as items.

No `docker-compose.override.yml`. Compose loads that file automatically on the command line too, and nothing needs overriding.

---

## 5. CI Impact (verified 2026-12-02, before planning)

A scratch solution containing a `.dcproj` was built with the `dotnet` CLI on SDK **10.0.404** (the CI major version) and **11.0.100**:
- `dotnet restore`, `build` and `format --verify-no-changes` all exited with `0`.
- The CLI skips the `.dcproj`: it is not built and the Docker SDK is not resolved. `dotnet format` only prints its generic "warnings while loading the workspace" line.

So the solution can include the `.dcproj` without changing the CI build steps. The real CI run on the PR confirms this on Linux.

---

## 6. Verification

1. `dotnet build -c Release`, `dotnet test` and `dotnet format --verify-no-changes` with the updated solution.
2. Build `docker-compose.dcproj` with Visual Studio 2022's `MSBuild.exe`. This is as close to an F5 check as I can get; pressing F5 and debugging must be done by the user.
3. `docker compose config` with a throwaway env file.
4. `docker compose up -d --build` with a throwaway project name, on alternate ports and with test credentials, so the developer's own `.env` and data aren't touched:
   - health check returns `200`,
   - a purchase is created and read back,
   - migrations were applied at startup,
   - `docker compose up -d postgres` starts only the database.
5. Remove everything (`down -v`).

---

## 7. Risks

| Risk | Mitigation |
|---|---|
| Behaviour differs on Linux CI | Verified on SDK 10 and 11 locally; the PR's CI run confirms it. |
| Visual Studio fast mode expects the template stage names | The Dockerfile uses the standard names (`base`, `build`, `publish`, `final`). |
| The password is visible in `docker inspect` as an environment variable | Acceptable for local development. Documented. |
| First image build is slow (SDK image pull) | One-time cost; layer caching keeps restores fast afterwards. |
