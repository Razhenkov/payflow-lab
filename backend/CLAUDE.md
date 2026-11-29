
# PayFlow Lab — Backend Development Instructions

These instructions apply to the backend application.

Always follow the root ../CLAUDE.md file for shared project requirements, business rules, architecture and safety requirements.

## 1. Technology Stack

Use:

- .NET 10 LTS
- C#
- ASP.NET Core Web API
- Entity Framework Core
- PostgreSQL
- Swagger / OpenAPI
- xUnit

Do not change the technology stack without approval.

## 2. Backend Architecture

Use Clean Architecture with a modular monolith structure.

Expected solution structure:

backend/
│
├── PayFlowLab.sln
│
├── src/
│   ├── PayFlowLab.Api/
│   ├── PayFlowLab.Application/
│   ├── PayFlowLab.Domain/
│   └── PayFlowLab.Infrastructure/
│
└── tests/
    ├── PayFlowLab.UnitTests/
    └── PayFlowLab.IntegrationTests/

### Domain Layer

Contains:

- Entities
- Value Objects
- Enumerations
- Domain Events where appropriate
- Business Rules
- Domain Exceptions

The Domain layer must not depend on Entity Framework Core or ASP.NET Core.

### Application Layer

Contains:

- Application Services
- Use Cases
- Commands and Queries where useful
- DTOs
- Validation
- Interfaces
- Application-level orchestration

Business use cases must not depend directly on infrastructure implementations.

### Infrastructure Layer

Contains:

- Entity Framework Core
- PostgreSQL configuration
- DbContext
- Entity configurations
- Database migrations
- Repository implementations where needed
- Acquirer simulator implementations

### API Layer

Contains:

- Controllers or endpoint definitions
- Middleware
- Dependency injection configuration
- API configuration
- Authentication and authorization if introduced
- Swagger/OpenAPI configuration

Keep API endpoints thin.

## 3. Coding Standards

- Follow modern C# conventions.
- Use nullable reference types.
- Use dependency injection.
- Use async/await for asynchronous operations.
- Pass CancellationToken where appropriate.
- Avoid unnecessary static classes.
- Avoid unnecessary abstractions.
- Keep methods focused.
- Use descriptive names.
- Use DTOs for API communication.
- Never expose EF Core entities directly through API endpoints.
- Use appropriate HTTP status codes.
- Use consistent error handling.
- Prefer Problem Details for API errors.

Do not introduce architectural libraries without a clear justification.

## 4. Database and Entity Framework Core

Use PostgreSQL with Entity Framework Core.

Requirements:

- Use Fluent API for entity configuration where appropriate.
- Keep entity configurations separate.
- Use migrations for schema changes.
- Do not automatically create production schemas at application startup.
- Configure indexes and unique constraints where required.
- Use explicit relationships.
- Avoid unnecessary cascade deletes.
- Use UTC timestamps.
- Use decimal for monetary amounts.

Never use float or double for financial values.

Currency must be represented explicitly using ISO 4217 currency codes.

## 5. Transaction Engine

The transaction engine must be designed independently of the acquirer simulator implementation.

Define a clear application-facing abstraction for processing transactions.

Potential transaction types:

- Purchase
- Authorization
- Capture
- Refund
- Reversal

Potential transaction statuses:

- Pending
- Approved
- Declined
- Failed
- TimedOut
- Reversed
- Refunded

Define and validate allowed status transitions.

Consider idempotency and duplicate transaction handling.

Persist transaction events or processing history where appropriate.

## 6. Acquirer Simulator

The acquirer simulator must be configurable.

It should eventually support:

- Always approve.
- Always decline.
- Decline above a configured amount.
- Decline below a configured amount.
- Return a configured response code.
- Return a configured response message.
- Simulate processing delays.
- Simulate timeouts.
- Simulate acquirer unavailable.
- Simulate communication errors.
- Detect duplicate transaction identifiers.
- Simulate refund and reversal outcomes.

Support deterministic scenarios for automated testing.

Random response distributions should be configurable and reproducible when a seed is provided.

Never hardcode acquirer behavior inside controllers.

## 7. API Design

Use RESTful API conventions.

Group endpoints by domain.

Potential API groups:

- /api/merchants
- /api/terminals
- /api/cards
- /api/transactions
- /api/acquirers
- /api/acquirer-scenarios

These are proposed routes, not finalized contracts.

Use:

- Request DTOs.
- Response DTOs.
- Input validation.
- Pagination for lists.
- Filtering and sorting where appropriate.
- Consistent error responses.
- OpenAPI documentation.

Do not expose internal implementation details.

## 8. Security and Configuration

- Never store real card information.
- Never store CVV/CVC or PIN.
- Never log sensitive payment information.
- Use configuration for simulator behavior.
- Use environment variables or user secrets for credentials.
- Do not commit secrets.
- Provide placeholder values in .env.example.
- Clearly identify all payment processing as simulated.

## 9. Testing

Use xUnit.

Prioritize:

- Domain entity tests.
- Transaction lifecycle tests.
- State transition tests.
- Acquirer scenario tests.
- Response generation tests.
- Duplicate transaction tests.
- Timeout tests.
- Application service tests.
- API integration tests.

Tests must be deterministic.

Never call real payment services.

## 10. Backend Development Workflow

Before implementing:

1. Read the root CLAUDE.md.
2. Inspect the existing solution.
3. Identify the affected projects.
4. Propose an implementation plan.

After implementing:

1. Run dotnet build.
2. Run dotnet test.
3. Add or update migrations if necessary.
4. Fix errors introduced by the changes.
5. Report changed files and test results.

Do not modify frontend files unless explicitly requested.



## API Architecture – ASP.NET Core Minimal APIs

The backend must use ASP.NET Core Minimal APIs.

Follow a thin API / rich Application architecture.

### API Layer Rules

- Use Minimal APIs instead of MVC controllers.
- Keep endpoint handlers extremely thin.
- Organize endpoints by feature using extension methods.
- Map endpoint groups using `MapGroup`.
- Use dependency injection to invoke Application use cases.
- API endpoints must not contain business logic or transaction-processing workflows.
- API endpoints must not access Entity Framework Core DbContext directly.
- Keep HTTP-specific concerns in the API layer.
- Use CancellationToken in asynchronous endpoint operations.
- Configure OpenAPI documentation.

### Application Layer Rules

- All application use cases and business workflows belong in PayFlowLab.Application.
- Organize Application code by feature.
- Use clear use-case interfaces and implementations.
- Application orchestrates Domain behavior and Infrastructure abstractions.
- Application must not depend on the API or Infrastructure projects.
- Define abstractions for persistence and external integrations in Application where appropriate.
- Implement validation and application-level error handling.

### Domain Layer Rules

- Domain contains entities, value objects, enums, domain events, and business invariants.
- Domain must remain independent of ASP.NET Core, EF Core, and other infrastructure frameworks.
- Business rules must be enforced by the Domain model where appropriate.

### Endpoint Design

Each feature should expose its endpoints through a dedicated extension class.

Example:
- MerchantEndpoints
- TerminalEndpoints
- CardEndpoints
- TransactionEndpoints
- AcquirerScenarioEndpoints

Endpoint handlers should only:
1. Receive and bind HTTP requests.
2. Invoke the appropriate Application use case.
3. Map the application result to an HTTP response.

Do not implement transaction processing, acquirer simulation, validation workflows, or business decisions inside endpoint handlers.
