
# PayFlow Lab

### Explore. Simulate. Understand. Payments.

**PayFlow Lab** is an educational payment transaction simulator designed to demonstrate how card payment processing works behind the scenes.

It provides a controlled environment where developers and learners can explore payment flows, simulate transaction outcomes, configure acquirer responses, and observe how different scenarios affect transaction processing — without connecting to real payment networks or moving actual money.

The project is built as a full-stack application using **ASP.NET Core, React, TypeScript, and PostgreSQL**.

---

## Overview

Payment processing involves multiple components working together: merchants, payment terminals, cards, acquiring systems, and transaction processing services.

PayFlow Lab brings these concepts together in one interactive environment.

Users can:

- Create and manage simulated merchants.
- Register and configure virtual POS terminals.
- Generate fictional payment cards for testing.
- Submit simulated payment transactions.
- Configure acquirer profiles and response scenarios.
- Simulate approved, declined, failed, and timed-out transactions.
- Explore transaction lifecycles and processing events.
- Perform simulated refunds and reversals.
- Monitor transaction activity through a dashboard.

The goal is to make payment processing easier to understand through experimentation and practical examples.

## Features

### Merchant Management
Create and manage fictional merchants that initiate payment transactions within the simulator.

### POS Terminal Management
Configure virtual POS terminals and associate them with merchants.

### Simulated Cards
Generate fictional payment cards for use in testing different transaction scenarios.

### Transaction Processing
Execute simulated payment operations and follow their lifecycle from initiation to final outcome.

Supported transaction types are planned to include:

- Purchase
- Authorization
- Capture
- Refund
- Reversal

### Acquirer Simulator
Configure how the simulated acquiring system responds to incoming transactions.

Possible scenarios include:

- Transaction approved
- Transaction declined
- Insufficient funds
- Invalid card
- Expired card
- Processing delay
- Timeout
- Acquirer unavailable
- Communication error

### Transaction Monitoring
Explore transaction history, statuses, response codes, processing details, and related transaction events.

### Refunds and Reversals
Understand how refunds and reversals differ and how they relate to the original transaction.

---

## Technology Stack

| Area | Technology |
|---|---|
| Backend | .NET 10 LTS |
| API | ASP.NET Core Web API |
| Architecture | Clean Architecture / Modular Monolith |
| Frontend | React + TypeScript |
| Build Tool | Vite |
| UI Framework | Material UI (MUI) |
| Routing | React Router |
| Server State | TanStack Query |
| Database | PostgreSQL |
| ORM | Entity Framework Core |
| Containers | Docker / Docker Compose |
| Testing | xUnit and frontend testing tools |

---

## Architecture

PayFlow Lab follows a modular monolith architecture with a clear separation of responsibilities.

The backend uses Clean Architecture principles to keep business rules independent from infrastructure and presentation concerns.

```text
PayFlowLab/
│
├── backend/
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
│   └── payflowlab-web/
│
├── infrastructure/
│   ├── docker/
│   └── database/
│
├── docker-compose.yml
├── .env.example
├── CLAUDE.md
└── README.md
```

### Backend Layers

- **API** – HTTP endpoints, request validation, and response handling.
- **Application** – Use cases, application services, and orchestration.
- **Domain** – Core business entities, rules, and transaction lifecycle logic.
- **Infrastructure** – Database access, Entity Framework Core, and external infrastructure integrations.

### Frontend

The frontend is organized by feature, with reusable components and a centralized API integration layer.

The React application communicates with the backend through REST APIs. The backend remains the source of truth for transaction processing and business rules.

---

## Payment Simulation Flow

A simplified simulated purchase follows this flow:

```mermaid
flowchart TD
    A[User initiates a purchase] --> B[Select merchant and POS terminal]
    B --> C[Select fictional payment card]
    C --> D[Submit transaction]
    D --> E[Backend validates request]
    E --> F[Transaction processing engine]
    F --> G[Simulated acquirer]
    G --> H{Acquirer response}
    H -->|Approved| I[Transaction Approved]
    H -->|Declined| J[Transaction Declined]
    H -->|Timeout| K[Transaction Timed Out]
    H -->|Error| L[Transaction Failed]
    I --> M[Store transaction events]
    J --> M
    K --> M
    L --> M
    M --> N[Display transaction result]
```

Each transaction is recorded with its relevant status, response information, and processing events to help users understand what happened during execution.

---

## Getting Started

### Prerequisites

Before running the project, make sure you have:

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Node.js](https://nodejs.org/)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [Git](https://git-scm.com/)

### Clone the repository

```bash
git clone https://github.com/YOUR_USERNAME/PayFlowLab.git
cd PayFlowLab
```

### Configure environment variables

Copy the example environment file:

```bash
cp .env.example .env
```

Update the values according to your local development environment.

Do not commit secrets or local environment files to Git.

### Start the local environment

PostgreSQL and the API run together with Docker Compose:

```bash
docker compose up -d --build
```

The API is then at http://localhost:8080 (Scalar UI: http://localhost:8080/scalar/v1).

In Visual Studio, open `backend/PayFlowLab.slnx`, set **docker-compose** as the startup project and press **F5** to start the same environment with the debugger attached.

To run the API outside Docker instead, start only the database (`docker compose up -d postgres`) and see [backend/README.md](backend/README.md#running-the-api-outside-docker).

### Run the frontend

Open another terminal:

```bash
cd frontend/payflowlab-web
npm install
npm run dev
```

The exact startup commands and configuration may evolve as the project develops.

---

## Project Status

<sub>Active development</sub>

PayFlow Lab is being developed incrementally, with an initial focus on establishing the application foundation and implementing the core payment simulation workflow.

Planned development phases:

- [ ] Project foundation and development environment
- [ ] Backend architecture and database integration
- [ ] Merchant and POS terminal management
- [ ] Fictional card management
- [ ] Core transaction processing engine
- [ ] Acquirer simulator and configurable scenarios
- [ ] Transaction history and monitoring dashboard
- [ ] Refund and reversal workflows
- [ ] Automated tests and documentation
- [ ] Docker-based deployment improvements

Features and implementation details may change during development.

---

## Security and Scope

**PayFlow Lab is strictly an educational simulator.**

It does not connect to real payment networks, banks, payment processors, or acquiring systems.

It does not initiate real financial transactions or move money.

The application uses fictional data only.

The project must never collect, store, or process real:

- Primary Account Numbers (PAN)
- Card Verification Values (CVV/CVC)
- PINs
- Magnetic stripe or track data
- Cardholder personal or financial information

All simulated cards, merchants, terminals, and transaction data are intended exclusively for demonstration and testing.

---

## Learning Objectives

PayFlow Lab is intended to help developers and payment enthusiasts understand:

- The basic lifecycle of a card payment.
- The responsibilities of merchants, POS terminals, and acquirers.
- Authorization, capture, refund, and reversal concepts.
- Transaction statuses and response codes.
- How payment processing errors and timeouts can occur.
- How to design and test transaction-oriented backend systems.
- How a modern full-stack application can model a complex business domain.

---

## Contributing

Contributions, suggestions, and discussions are welcome.

If you have an idea for a new simulation scenario, an architectural improvement, or an educational feature, feel free to open an issue or submit a pull request.

When contributing, please follow the project's architecture guidelines and keep all payment-related data fictional.

---

## License

The license for this project has not yet been selected.

---

**PayFlow Lab** — Learn payment processing by simulating it.
