
# Task 001 – Initial Backend Setup and Project Structure

**Task ID:** 001  
**Status:** Planned  
**Priority:** High  
**Area:** Backend  
**Type:** Infrastructure / Foundation

---

## 1. Objective

Establish the initial backend foundation for PayFlow Lab using .NET 10 LTS and ASP.NET Core Minimal APIs.

The goal is to create a clean, maintainable, and extensible backend solution following Clean Architecture principles.

The backend must provide a working foundation for future payment simulation features while keeping responsibilities clearly separated between the API, Application, Domain, and Infrastructure layers.

No actual payment processing functionality is included in this task.

---

## 2. Technology Stack

The backend must use the following technologies:

| Component | Technology |
|---|---|
| Framework | .NET 10 LTS |
| API | ASP.NET Core Minimal APIs |
| Language | C# |
| Architecture | Clean Architecture |
| Database | PostgreSQL |
| ORM | Entity Framework Core |
| API Documentation | OpenAPI |
| Testing | xUnit |
| Containerization | Docker |

Use stable, compatible package versions.

---

## 3. Solution Structure

Create a backend solution with the following structure:

```text
backend/
│
├── PayFlowLab.sln
│
├── src/
│   ├── PayFlowLab.Api/
│   │   ├── Endpoints/
│   │   ├── Extensions/
│   │   ├── Middleware/
│   │   ├── Configuration/
│   │   ├── Program.cs
│   │   └── appsettings.json
│   │
│   ├── PayFlowLab.Application/
│   │   ├── Abstractions/
│   │   ├── Common/
│   │   └── DependencyInjection.cs
│   │
│   ├── PayFlowLab.Domain/
│   │
│   └── PayFlowLab.Infrastructure/
│       ├── Persistence/
│       └── DependencyInjection.cs
│
└── tests/
    ├── PayFlowLab.UnitTests/
    └── PayFlowLab.IntegrationTests/
```

The structure should allow additional features to be organized independently as the application grows.

---

## 4. Architectural Requirements

Implement the following project dependency rules:

- API depends on Application and Infrastructure.
- Application depends on Domain.
- Infrastructure depends on Application and Domain.
- Domain has no dependencies on other PayFlow Lab projects.

### 4.1 API Layer

The API must:

- Use ASP.NET Core Minimal APIs.
- Avoid MVC controllers.
- Organize endpoints using feature-based endpoint groups.
- Keep endpoint handlers thin.
- Delegate application operations to Application use cases.
- Avoid containing business logic.
- Avoid accessing DbContext directly.
- Support dependency injection.
- Expose OpenAPI documentation.

### 4.2 Application Layer

The Application layer must:

- Contain application use cases and workflows.
- Define abstractions required by application operations.
- Contain application-level validation.
- Coordinate Domain behavior and Infrastructure abstractions.
- Register its services through a dedicated dependency injection extension.
- Have no dependency on API or Infrastructure.

No payment transaction implementation is required in this task.

### 4.3 Domain Layer

The Domain layer must:

- Remain independent of infrastructure and presentation frameworks.
- Be prepared to contain entities, value objects, enums, domain events, and business rules.
- Avoid dependencies on ASP.NET Core and Entity Framework Core.

Do not create unnecessary placeholder domain entities.

### 4.4 Infrastructure Layer

The Infrastructure layer must:

- Provide the Entity Framework Core integration.
- Configure PostgreSQL connectivity.
- Contain the persistence configuration.
- Register its services through a dedicated dependency injection extension.
- Keep database implementation details outside Application and Domain.

---

## 5. Database Requirements

Configure Entity Framework Core with PostgreSQL.

Requirements:

- Use Npgsql as the EF Core PostgreSQL provider.
- Configure the database connection through application configuration.
- Support environment-specific configuration.
- Keep connection strings and credentials out of source control.
- Prepare the project for future EF Core migrations.
- Ensure Infrastructure owns database registration and configuration.

No business tables or payment entities need to be created yet.

---

## 6. API Requirements

The application must expose a basic health endpoint:

`GET /api/health`

Expected response:

```json
{
  "status": "Healthy"
}
```

The API must also expose OpenAPI documentation in the development environment.

The health endpoint must not require database connectivity to report application health. Database health checks can be added separately in a future task.

---

## 7. Configuration and Dependency Injection

Implement clean dependency injection registration.

Requirements:

- `AddApplication()` extension method in Application.
- `AddInfrastructure(configuration)` extension method in Infrastructure.
- Centralized registration of required services.
- Environment-specific application settings.
- Configuration validation where appropriate.
- No hardcoded credentials or connection strings.

Keep `Program.cs` focused on application startup, middleware configuration, dependency registration, and endpoint mapping.

---

## 8. Logging and Error Handling

Establish a basic foundation for:

- Structured application logging.
- Consistent exception handling.
- Appropriate HTTP error responses.
- Development-friendly error details.
- Production-safe error responses.

Do not introduce a complex logging or observability platform at this stage.

---

## 9. Testing Requirements

Create the unit and integration test projects.

### Unit Tests

- Verify that the test project builds and executes successfully.
- Establish the conventions for future Application and Domain unit tests.

### Integration Tests

- Establish an ASP.NET Core integration testing setup.
- Verify that the API starts successfully.
- Verify that `GET /api/health` returns HTTP 200.
- Verify that the health response contains the expected status.

Tests should not depend on a developer's local PostgreSQL instance.

---

## 10. Out of Scope

The following functionality must NOT be implemented in this task:

- Merchant management.
- POS terminal management.
- Simulated card management.
- Payment transaction processing.
- Acquirer simulation.
- Authorization and capture.
- Refunds and reversals.
- Transaction history.
- Authentication and authorization.
- Frontend integration.
- Production deployment infrastructure.

These features will be addressed through separate tasks.

---

## 11. Acceptance Criteria

The task is considered complete when:

- [ ] The .NET 10 solution is created successfully.
- [ ] All four backend projects exist.
- [ ] Unit and integration test projects exist.
- [ ] Project references follow the defined Clean Architecture dependency rules.
- [ ] ASP.NET Core Minimal APIs are configured.
- [ ] No MVC controllers are introduced.
- [ ] The API exposes `GET /api/health`.
- [ ] OpenAPI documentation is available in development.
- [ ] Application dependency injection is configured.
- [ ] Infrastructure dependency injection is configured.
- [ ] PostgreSQL and EF Core are configured.
- [ ] Database credentials are not committed to source control.
- [ ] Basic logging and exception handling are configured.
- [ ] Unit tests execute successfully.
- [ ] Integration tests execute successfully.
- [ ] The entire solution builds without errors.
- [ ] The backend can be started locally using documented instructions.

---

## 12. Expected Deliverables

At the end of this task, the repository should contain:

1. A working .NET 10 backend solution.
2. Four projects following Clean Architecture.
3. Unit and integration test projects.
4. A configured ASP.NET Core Minimal API application.
5. A basic health endpoint.
6. PostgreSQL and EF Core configuration.
7. Dependency injection registration.
8. Basic logging and error handling.
9. Updated backend setup documentation.

---

## 13. Definition of Done

The backend foundation is considered ready when a developer can:

1. Clone the repository.
2. Configure the required environment variables.
3. Start the backend.
4. Access the health endpoint.
5. Access the OpenAPI documentation in development.
6. Run the automated tests.
7. Build the complete backend solution successfully.

The resulting foundation must be ready for the next task: implementing the first simulated purchase transaction workflow.
