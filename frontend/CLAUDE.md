
# PayFlow Lab — Frontend Development Instructions

These instructions apply to the frontend application.

Always follow the root ../CLAUDE.md file for shared project requirements, business rules, architecture and safety requirements.

## 1. Technology Stack

Use:

- React
- TypeScript
- Vite
- Material UI (MUI)
- React Router
- TanStack Query

Use strict TypeScript configuration.

Do not introduce additional frontend frameworks or UI libraries without approval.

## 2. Frontend Architecture

Use feature-based organization.

Expected structure:

frontend/
│
├── payflowlab-web/
│   ├── public/
│   └── src/
│       ├── app/
│       │   ├── router/
│       │   └── providers/
│       │
│       ├── components/
│       │
│       ├── features/
│       │   ├── dashboard/
│       │   ├── transactions/
│       │   ├── cards/
│       │   ├── terminals/
│       │   ├── merchants/
│       │   └── acquirer-scenarios/
│       │
│       ├── layouts/
│       ├── services/
│       ├── hooks/
│       ├── theme/
│       └── types/

Keep feature-specific components and logic inside their respective feature directories.

Shared components should be placed in components/.

Avoid creating abstractions for components used only once unless there is a clear reason.

## 3. React and TypeScript Standards

- Use functional components.
- Use React hooks.
- Keep TypeScript strict mode enabled.
- Avoid any.
- Define explicit interfaces and types.
- Keep components focused.
- Separate UI logic from API communication.
- Use reusable components where appropriate.
- Avoid unnecessary global state.
- Follow React best practices.

## 4. State Management

Use TanStack Query for server state.

Use React state for local component state.

Use React Context only for appropriate application-wide concerns.

Do not introduce Redux or another global state library without a demonstrated requirement and approval.

## 5. Routing

Use React Router.

Organize routes by application feature.

Potential routes:

- /dashboard
- /transactions
- /transactions/:id
- /cards
- /terminals
- /merchants
- /acquirers
- /acquirer-scenarios

Keep navigation consistent and predictable.

## 6. API Integration

The ASP.NET Core backend is the source of truth for business data and validation.

Requirements:

- Centralize API communication.
- Use a dedicated API client/service layer.
- Keep API base URL in environment configuration.
- Use VITE_API_BASE_URL.
- Do not hardcode API URLs in components.
- Define typed request and response models.
- Handle loading states.
- Handle empty states.
- Handle validation errors.
- Handle server errors.
- Use TanStack Query for fetching and mutations.
- Invalidate relevant queries after successful mutations.

Use the backend OpenAPI contract as the source of truth.

Do not invent API endpoints or request models.

Coordinate API contract changes with backend development.

## 7. UI and Design Standards

Use Material UI consistently.

The application should look like a professional fintech testing platform.

Prioritize:

- Clean dashboard layouts.
- Clear transaction tables.
- Easy transaction creation.
- Detailed transaction inspection.
- Clear status indicators.
- Readable request and response details.
- Consistent navigation.
- Responsive layouts.
- Accessible forms and controls.

Avoid unnecessary visual complexity.

Use a consistent theme, spacing system, typography and color palette.

Make transaction statuses distinguishable without relying on color alone.

## 8. Main Screens

### Dashboard

Should eventually display:

- Total transactions.
- Approved transactions.
- Declined transactions.
- Failed transactions.
- Approval rate.
- Recent transactions.
- Transaction volume.
- Scenario activity.

### Transactions

Should provide:

- Transaction list.
- Search.
- Filtering.
- Pagination.
- Transaction status.
- Transaction type.
- Amount and currency.
- Processing duration.

### Transaction Details

Should display:

- Transaction information.
- Merchant.
- Terminal.
- Simulated card identifier.
- Acquirer profile.
- Acquirer request.
- Acquirer response.
- Processing events.
- Final status.

### Cards

Should allow users to manage fictional simulated cards.

### Terminals

Should allow users to manage POS terminals.

### Merchants

Should allow users to manage fictional merchants.

### Acquirer Scenarios

Should allow users to configure simulated acquirer behavior.

These screens should be developed incrementally.

## 9. Forms and Validation

- Use consistent form patterns.
- Validate required fields.
- Display validation errors clearly.
- Prevent accidental duplicate submissions.
- Display backend validation errors.
- Confirm consequential actions.
- Use appropriate loading indicators.

Frontend validation improves usability but never replaces backend validation.

## 10. Payment Simulation Safety

- Clearly identify the application as a simulator.
- Use fictional test card data only.
- Never request real PAN, CVV/CVC, PIN or track data.
- Never display real cardholder information.
- Make it clear that simulated approvals do not move money.
- Mask or tokenize fictional card identifiers where appropriate.

## 11. Testing

Use the existing test setup if available.

If no test framework exists, propose a suitable React testing setup before introducing it.

Test:

- Form validation.
- Transaction creation.
- Transaction status rendering.
- Search and filtering.
- Loading and error states.
- Critical user interactions.

## 12. Frontend Development Workflow

Before implementing:

1. Read the root CLAUDE.md.
2. Inspect the existing frontend.
3. Review the backend OpenAPI contract when integrating APIs.
4. Propose an implementation plan.

After implementing:

1. Run linting if configured.
2. Run TypeScript checks.
3. Run relevant tests.
4. Run the production build.
5. Fix errors introduced by changes.
6. Report modified files and verification results.

Do not modify backend files unless explicitly requested.
