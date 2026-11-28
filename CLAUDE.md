
# PayFlow Lab — Project Instructions

## 1. Project Overview

PayFlow Lab is an educational payment transaction simulator and testing platform.

The application simulates a payment ecosystem, including:

- Merchants
- POS terminals
- Simulated payment cards
- Payment transactions
- Acquirer servers
- Issuer responses (future extension)
- Transaction processing
- Payment scenarios
- Transaction monitoring and reporting

The application is intended for development, testing, demonstrations and educational purposes.

IMPORTANT: This is a simulator only. It must never connect to real payment networks, process real payments, or handle real cardholder data.

## 2. Product Vision

PayFlow Lab should provide a configurable environment where developers and testers can simulate realistic payment scenarios.

Users should be able to:

- Create and manage merchants.
- Configure POS terminals.
- Create simulated payment cards.
- Configure acquirer profiles.
- Create purchase and authorization transactions.
- Simulate acquirer responses.
- Configure response rules and scenarios.
- Simulate approvals and declines.
- Simulate communication failures and timeouts.
- Simulate refunds and reversals.
- Inspect transaction request and response details.
- Monitor transaction processing.
- Generate transactions automatically.
- Analyze transaction statistics.

The simulator should eventually support multiple configurable acquirer profiles and different response behaviors.

## 3. Technology Stack

Use the following technologies:

### Backend
- .NET 10 LTS
- ASP.NET Core Web API
- C#
- Entity Framework Core
- PostgreSQL
- Swagger / OpenAPI
- xUnit

### Frontend
- React
- TypeScript
- Vite
- Material UI (MUI)
- React Router
- TanStack Query

### Infrastructure
- Docker
- Docker Compose
- PostgreSQL

### Future extensions
- SignalR for real-time updates.
- Redis if caching or distributed coordination becomes necessary.
- Automated transaction generation.

Do not introduce additional technologies without explaining the reason and obtaining approval.

## 4. Repository Architecture

This project uses a monorepo approach.

Backend and frontend must remain independently structured and buildable.

Expected structure:

PayFlowLab/
│
├── CLAUDE.md
├── README.md
├── docker-compose.yml
├── .env.example
│
├── backend/
│   ├── CLAUDE.md
│   ├── PayFlowLab.sln
│   ├── src/
│   │   ├── PayFlowLab.Api/
│   │   ├── PayFlowLab.Application/
│   │   ├── PayFlowLab.Domain/
│   │   └── PayFlowLab.Infrastructure/
│   │
│   └── tests/
│       ├── PayFlowLab.UnitTests/
│       └── PayFlowLab.IntegrationTests/
│
├── frontend/
│   ├── CLAUDE.md
│   └── payflowlab-web/
│
└── infrastructure/
    ├── docker/
    └── database/

Do not mix frontend and backend source code.

## 5. Architecture Principles

Use a modular monolith architecture.

Do not introduce microservices at the beginning.

Follow these principles:

- Separation of concerns.
- Dependency inversion.
- SOLID principles where appropriate.
- Clean Architecture.
- Dependency injection.
- Explicit API contracts.
- Maintainable and testable code.
- Feature-based organization in the frontend.

Avoid unnecessary abstractions and overengineering.

## 6. Main Business Domains

The initial domain should include the following concepts.

### Merchant
Represents a merchant accepting simulated payments.

### Terminal
Represents a POS terminal belonging to a merchant.

### Simulated Card
Represents a fictional payment card used for transaction simulation.

### Acquirer Profile
Represents a simulated acquiring institution.

### Acquirer Scenario
Defines how the simulated acquirer should respond to incoming requests.

### Transaction
Represents a payment operation.

Potential transaction types:

- Purchase
- Authorization
- Capture
- Refund
- Reversal

Potential statuses:

- Pending
- Approved
- Declined
- Failed
- TimedOut
- Reversed
- Refunded

### Transaction Event
Represents an event during transaction processing.

Examples:

- TransactionCreated
- AuthorizationRequested
- AcquirerResponseReceived
- TransactionApproved
- TransactionDeclined
- TransactionTimedOut
- ReversalRequested

These are initial concepts. Do not implement all entities immediately. First define the domain model, relationships and business rules.

## 7. Transaction Processing

The transaction engine is one of the most important parts of PayFlow Lab.

A typical purchase flow:

1. User creates a transaction through the frontend.
2. Backend validates the transaction.
3. Transaction is created with Pending status.
4. Transaction engine sends a simulated authorization request to the configured acquirer.
5. Acquirer simulator evaluates the configured scenario.
6. Acquirer simulator generates a response.
7. Transaction status is updated.
8. Transaction response and processing events are persisted.
9. Frontend displays the result.

The system must distinguish between:

- Business transaction status.
- Technical processing outcome.
- Acquirer response.

A simulated approval does not mean that money has moved.

## 8. Security and Safety

- Use fictional card data only.
- Never store CVV/CVC, PIN or track data.
- Never request real PAN or real cardholder information.
- Never connect to real payment networks.
- Do not claim PCI compliance.
- Clearly identify simulated transactions.
- Use environment variables for secrets.
- Never commit credentials or secrets.
- Avoid logging sensitive information.

## 9. Development Standards

- Write maintainable and readable code.
- Use meaningful naming conventions.
- Use asynchronous programming for I/O.
- Validate data at appropriate boundaries.
- Handle errors explicitly.
- Store timestamps in UTC.
- Keep documentation updated.
- Write tests for important business rules.
- Avoid unnecessary dependencies.

## 10. Claude Code Working Rules

When working on this project:

1. Inspect the existing repository before making changes.
2. Read this root instruction file.
3. Read the relevant backend or frontend CLAUDE.md file.
4. Understand the existing implementation before modifying it.
5. Propose a plan before implementing substantial features.
6. Work incrementally.
7. Do not generate the entire application in one step.
8. Do not make major architectural decisions without approval.
9. Run builds and tests after implementation.
10. Fix errors introduced by your changes.
11. Report changed files and verification results.
12. Never claim that a build or test passed unless it was actually executed.

## 11. Development Phases

Phase 1: Project foundation
- Create monorepo structure.
- Create .NET solution.
- Create React application.
- Configure PostgreSQL.
- Configure Docker Compose.
- Configure initial API and health checks.

Phase 2: Base entities
- Merchants.
- Terminals.
- Simulated cards.

Phase 3: Transaction engine
- Transaction creation.
- Validation.
- Transaction lifecycle.
- Transaction history.

Phase 4: Acquirer simulator
- Acquirer profiles.
- Response rules.
- Configurable scenarios.
- Delays and timeouts.
- Simulated response codes.

Phase 5: Frontend transaction management
- Transaction creation.
- Transaction list.
- Transaction details.
- Request and response inspection.

Phase 6: Advanced simulation
- Refunds.
- Reversals.
- Automatic transaction generation.
- Real-time monitoring.

Phase 7: Quality and documentation
- Automated testing.
- Logging.
- Monitoring.
- Documentation.
- Deployment preparation.

## 12. First Task

Do not start implementing the entire application.

First:

1. Inspect the repository.
2. Propose the initial architecture.
3. Define project references.
4. Propose the initial domain model.
5. Define the transaction lifecycle.
6. Propose the initial API structure.
7. Present the implementation plan.

Wait for user approval before implementing the first phase.
