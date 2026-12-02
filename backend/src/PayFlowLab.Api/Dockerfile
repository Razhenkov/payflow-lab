# PayFlow Lab API image (local development; see docker-compose.yml at the repository root).
# Build context: backend/
#   docker build -f src/PayFlowLab.Api/Dockerfile -t payflowlab-api backend
#
# Stage names follow the Visual Studio container template (base/build/publish/final),
# which Visual Studio's fast-mode debugging relies on.

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
# Non-root user provided by the official .NET images.
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Project files first: the restore layer stays cached while only source code changes.
COPY src/PayFlowLab.Api/PayFlowLab.Api.csproj src/PayFlowLab.Api/
COPY src/PayFlowLab.Application/PayFlowLab.Application.csproj src/PayFlowLab.Application/
COPY src/PayFlowLab.Domain/PayFlowLab.Domain.csproj src/PayFlowLab.Domain/
COPY src/PayFlowLab.Infrastructure/PayFlowLab.Infrastructure.csproj src/PayFlowLab.Infrastructure/
RUN dotnet restore src/PayFlowLab.Api/PayFlowLab.Api.csproj

COPY src/ src/
RUN dotnet build src/PayFlowLab.Api/PayFlowLab.Api.csproj -c $BUILD_CONFIGURATION --no-restore

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish src/PayFlowLab.Api/PayFlowLab.Api.csproj -c $BUILD_CONFIGURATION --no-restore \
    -o /app/publish /p:UseAppHost=false

FROM base AS final
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "PayFlowLab.Api.dll"]
