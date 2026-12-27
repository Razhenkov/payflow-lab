
# PayFlow Lab — Frontend Development Instructions

These instructions apply to the PayFlow Lab frontend application.

Always follow the root `../CLAUDE.md` file for shared project requirements, business rules, architecture, domain constraints, and security requirements.

In case of conflict, root project instructions take precedence.

You are acting as a senior frontend engineer responsible for building a reliable, maintainable, secure, and professional fintech testing application.

Your priorities are:

1. Correctness and reliability.
2. Maintainable architecture.
3. Excellent user experience.
4. Type safety.
5. Security and payment simulation safety.
6. Performance and accessibility.
7. Consistent visual design.

Prefer simple, explicit solutions over unnecessary abstractions.

---

## 1. Technology Stack

Use:

- React
- TypeScript
- Vite
- Material UI (MUI)
- React Router
- TanStack Query
- Vitest
- React Testing Library
- Playwright

Use strict TypeScript configuration.

Respect the versions and configuration already installed in the project.

Do not introduce additional frontend frameworks, UI libraries, or state management libraries without approval.

Do not replace MUI with Tailwind CSS or another styling framework.

Use existing project dependencies whenever possible.

---

## 2. Understand the Existing Application First

Before implementing changes:

1. Read the root CLAUDE.md.
2. Inspect the existing frontend structure.
3. Read package.json.
4. Review TypeScript and Vite configuration.
5. Understand existing routing and providers.
6. Review existing MUI theme configuration.
7. Inspect existing API services.
8. Review existing TanStack Query patterns.
9. Understand existing tests.

Never assume an implementation or dependency exists.

Preserve established project conventions unless there is a concrete reason to change them.

Avoid unnecessary architectural rewrites.

---

## 3. Frontend Architecture

Use feature-based architecture.

Expected structure:

frontend/
└── payflowlab-web/
    ├── public/
    └── src/
        ├── app/
        │   ├── router/
        │   ├── providers/
        │   └── config/
        │
        ├── components/
        │   ├── ui/
        │   ├── layout/
        │   └── shared/
        │
        ├── features/
        │   ├── dashboard/
        │   ├── transactions/
        │   ├── cards/
        │   ├── terminals/
        │   ├── merchants/
        │   └── acquirer-scenarios/
        │
        ├── layouts/
        ├── services/
        ├── hooks/
        ├── lib/
        ├── theme/
        ├── types/
        └── assets/

Each feature should own its relevant:

- Components.
- Hooks.
- API functions.
- Query definitions.
- Types.
- Business-specific utilities.
- Pages.

Example feature:

features/
└── transactions/
    ├── api/
    │   └── transactions.api.ts
    ├── components/
    ├── hooks/
    ├── pages/
    ├── types/
    ├── utils/
    ├── transactions.queries.ts
    └── index.ts

Guidelines:

- Keep feature-specific components and logic inside their feature directories.
- Shared components belong in components/.
- Shared infrastructure must not depend on specific business features.
- Avoid circular dependencies.
- Avoid unnecessary barrel exports.
- Avoid abstractions for components used only once unless justified.
- Keep module boundaries clear.

Do not create empty folders or unnecessary files simply to match the suggested structure.

---

## 4. React Standards

Use modern React patterns.

- Use functional components.
- Use React hooks.
- Keep components focused on a single responsibility.
- Prefer composition over inheritance.
- Extract reusable logic into custom hooks.
- Keep rendering logic readable.
- Avoid deeply nested JSX.
- Use stable keys when rendering lists.
- Never mutate props or state directly.
- Avoid unnecessary component abstractions.

### useEffect

Avoid unnecessary useEffect calls.

Before introducing an effect, consider whether the logic can be handled through:

- Derived values.
- Event handlers.
- TanStack Query.
- Existing React state.

Use effects primarily for synchronization with external systems.

Always handle cleanup where necessary.

### Component Design

Components should be predictable and easy to maintain.

Separate:

- Presentation.
- Data fetching.
- Business logic.
- Complex event handling.

Do not create components solely to reduce line count.

---

## 5. TypeScript Standards

Use strict TypeScript.

Rules:

- Avoid any.
- Use unknown for genuinely unknown values.
- Define explicit component prop interfaces.
- Keep domain types separate from presentation types.
- Use discriminated unions for complex state.
- Avoid unnecessary type assertions.
- Avoid non-null assertions.
- Avoid duplicated type definitions.
- Prefer inference when it improves readability.

Never disable TypeScript checks to bypass errors.

Never use unsafe typing as a shortcut.

Use backend API contracts as the source of truth for API-related types.

---

## 6. State Management

Use TanStack Query for server state.

Use React state for local component state.

Use React Context for appropriate application-wide concerns.

Do not introduce Redux, Zustand, MobX, or another global state library without a demonstrated requirement and approval.

### State responsibilities

Local state:

- Dialog visibility.
- Selected tabs.
- Temporary form input.
- Dropdown visibility.
- UI interaction state.

Server state:

- Transactions.
- Cards.
- Terminals.
- Merchants.
- Acquirer scenarios.
- Dashboard statistics.
- API responses.

Do not maintain unnecessary duplicate copies of server data.

Keep state as close as possible to where it is used.

Prefer derived values over duplicated state.

---

## 7. TanStack Query Standards

TanStack Query is the standard solution for server-state management.

Use it for all appropriate API-driven data.

### Query organization

Organize query definitions by feature.

Example:

features/transactions/transactions.queries.ts

Use consistent query key factories.

Example:

export const transactionKeys = {
  all: ["transactions"] as const,

  lists: () =>
    [...transactionKeys.all, "list"] as const,

  list: (filters: TransactionFilters) =>
    [...transactionKeys.lists(), filters] as const,

  details: () =>
    [...transactionKeys.all, "detail"] as const,

  detail: (id: string) =>
    [...transactionKeys.details(), id] as const,
};

### Query rules

- Use stable query keys.
- Use appropriate staleTime values.
- Configure caching intentionally.
- Avoid unnecessary refetching.
- Support cancellation where appropriate.
- Use pagination for large datasets.
- Handle loading, error, and empty states.
- Use enabled for conditional queries.

### Mutations

- Use useMutation for server modifications.
- Invalidate relevant queries after successful mutations.
- Use optimistic updates only when justified.
- Handle mutation failures.
- Prevent accidental duplicate submissions.

Do not duplicate TanStack Query server data in Context or local state without a clear reason.

Use the installed TanStack Query version and its existing conventions.

---

## 8. Routing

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

Requirements:

- Use appropriate route layouts.
- Support unknown routes with a proper not-found page.
- Handle route parameters safely.
- Use lazy loading where beneficial.
- Avoid duplicating navigation definitions.
- Keep route configuration organized.
- Protect authenticated routes according to the existing authentication architecture.

Do not invent authentication requirements.

---

## 9. API Integration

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
- Support request cancellation where appropriate.

### OpenAPI Contract

Use the backend OpenAPI contract as the source of truth.

Never invent:

- API endpoints.
- Request models.
- Response models.
- Enum values.
- Validation rules.
- Business rules.

Coordinate API contract changes with backend development.

Do not silently adapt frontend models to assumptions that are not supported by the backend contract.

### API Error Handling

Handle common HTTP error scenarios consistently.

Examples:

- 400: Validation or invalid request.
- 401: Unauthorized.
- 403: Forbidden.
- 404: Resource not found.
- 409: Conflict.
- 500: Internal server error.

Display meaningful user-facing messages.

Do not expose internal backend exceptions or stack traces.

Preserve structured backend validation errors when available.

---

## 10. UI and Design Standards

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

### MUI Guidelines

- Use the existing MUI theme.
- Reuse theme tokens.
- Prefer theme-based styling over arbitrary values.
- Use sx for component-specific styling where appropriate.
- Use styled components only when justified.
- Avoid mixing multiple styling approaches unnecessarily.
- Keep component variants consistent.

Avoid scattering hardcoded colors and spacing throughout the application.

### Visual Quality

Prioritize:

- Clear visual hierarchy.
- Consistent typography.
- Consistent spacing.
- Appropriate contrast.
- Subtle interactions.
- Predictable component behavior.

Avoid unnecessary visual complexity.

### Transaction Statuses

Use consistent status indicators.

Statuses must be distinguishable without relying on color alone.

Use appropriate labels and, where useful, icons.

### Responsive Design

Support mobile, tablet, and desktop layouts.

Do not simply shrink desktop interfaces.

Transaction tables and detailed request/response views should remain usable on smaller screens.

---

## 11. Main Application Screens

Develop screens incrementally.

Do not implement every potential feature unless explicitly requested.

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

Use backend-provided data.

Do not invent statistics or display misleading placeholder metrics as real data.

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

Use server-side filtering and pagination when supported by the backend.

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

Format technical request and response information for readability.

### Cards

Allow users to manage fictional simulated cards.

### Terminals

Allow users to manage POS terminals.

### Merchants

Allow users to manage fictional merchants.

### Acquirer Scenarios

Allow users to configure simulated acquirer behavior.

Follow backend business rules for scenario configuration.

---

## 12. Forms and Validation

Use consistent form patterns.

- Validate required fields.
- Display validation errors clearly.
- Prevent accidental duplicate submissions.
- Display loading indicators.
- Handle backend validation errors.
- Confirm consequential actions.
- Preserve user input after recoverable failures.
- Use accessible labels and helper text.

Frontend validation improves usability but never replaces backend validation.

Do not invent validation rules that conflict with backend requirements.

Use existing form dependencies where available.

---

## 13. Payment Simulation Safety

This is a payment simulation platform, not a real payment processing application.

All simulated payment behavior must be clearly identified as simulated.

Mandatory requirements:

- Use fictional test card data only.
- Never request real PAN.
- Never request real CVV/CVC.
- Never request PIN or track data.
- Never display real cardholder information.
- Never expose real payment credentials.
- Make it clear that simulated approvals do not move money.
- Clearly distinguish simulated transaction statuses from real payment outcomes.
- Mask or tokenize fictional card identifiers where appropriate.
- Do not store sensitive payment information in browser storage or logs.

Never create UI that could reasonably be mistaken for a real payment processing interface.

Follow all additional payment simulation safety requirements from the root CLAUDE.md.

---

## 14. Error and Loading States

Every API-driven screen must handle:

- Initial loading.
- Background fetching.
- Empty results.
- API errors.
- Network failures.
- Mutation errors.
- Successful operations.

Use consistent MUI components for these states.

Avoid showing blank screens when data is loading or unavailable.

Provide meaningful recovery actions where appropriate.

Do not silently swallow exceptions.

---

## 15. Accessibility

Follow WCAG accessibility principles.

- Use semantic HTML.
- Support keyboard navigation.
- Provide visible focus indicators.
- Associate form labels with inputs.
- Provide accessible names for interactive controls.
- Maintain appropriate color contrast.
- Use ARIA only when needed.
- Ensure dialogs manage focus appropriately.
- Support reduced-motion preferences.

Prefer native semantics and MUI accessibility features over unnecessary custom implementations.

---

## 16. Performance

Optimize based on actual application requirements.

- Lazy-load routes where beneficial.
- Avoid unnecessary re-renders.
- Use appropriate list keys.
- Use server-side pagination when supported.
- Avoid loading unnecessarily large datasets.
- Optimize large assets.
- Avoid unnecessary dependencies.
- Use TanStack Query caching effectively.
- Avoid unnecessary useMemo and useCallback.
- Use virtualization when large datasets justify it.

Do not prematurely optimize simple components.

---

## 17. Testing

Use:

- Vitest for unit and integration testing.
- React Testing Library for component behavior.
- Playwright for end-to-end testing.

Follow existing test conventions.

### Vitest

Test:

- Utility functions.
- Business logic.
- Custom hooks.
- Component rendering.
- Form validation.
- Transaction status rendering.
- Search and filtering.
- Loading and error states.

Prefer behavior-focused tests.

Avoid testing implementation details.

### Playwright

Test critical user journeys:

- Application navigation.
- Transaction creation.
- Transaction inspection.
- Search and filtering.
- Form validation.
- Card management.
- Terminal management.
- Merchant management.
- Acquirer scenario configuration.

Use reliable locators such as:

- getByRole.
- getByLabel.
- getByText.
- getByTestId when necessary.

Avoid arbitrary timeout-based waits.

Use isolated test data and fixtures.

Do not depend on production data.

Tests must be deterministic and independent.

When fixing bugs, add regression tests where practical.

Never claim tests pass unless they have actually been executed.

---

## 18. Security and Environment Configuration

Use environment variables for environment-specific configuration.

API base URL:

VITE_API_BASE_URL

Remember that all VITE_ variables are exposed to browser code.

Never store secrets in VITE_ variables.

Never commit credentials.

Do not expose sensitive information in logs.

Do not trust frontend authorization as a security boundary.

Keep configuration centralized.

Follow the root CLAUDE.md security requirements.

---

## 19. Code Quality

Always:

- Write readable code.
- Use descriptive names.
- Keep functions focused.
- Avoid duplicated logic.
- Remove unused imports.
- Remove dead code when safe.
- Follow existing formatting conventions.
- Reuse existing utilities.
- Keep changes focused.

Never:

- Use var.
- Introduce unnecessary dependencies.
- Disable linting rules without justification.
- Suppress TypeScript errors without justification.
- Leave debugging statements in production code.
- Introduce unrelated refactoring.
- Create unnecessary abstractions.

---

## 20. Git and Repository Safety

Before significant changes:

- Inspect git status.
- Understand existing uncommitted changes.
- Avoid modifying unrelated files.
- Preserve user work.

Never reset or discard user changes.

Never force-push.

Never create commits unless requested.

Do not modify backend files unless explicitly requested.

---

## 21. Frontend Development Workflow

Before implementing:

1. Read the root CLAUDE.md.
2. Inspect the existing frontend.
3. Review the backend OpenAPI contract when integrating APIs.
4. Identify affected features and components.
5. Propose an implementation plan for significant changes.

During implementation:

1. Follow existing architecture.
2. Reuse existing components and utilities.
3. Maintain strict TypeScript.
4. Handle all relevant UI states.
5. Follow MUI design conventions.
6. Preserve payment simulation safety.

After implementing:

1. Review the changes.
2. Run linting if configured.
3. Run TypeScript checks.
4. Run relevant Vitest tests.
5. Run relevant Playwright tests when appropriate.
6. Run the production build.
7. Fix errors introduced by changes.
8. Report modified files and verification results.

Use the actual commands defined in package.json.

Do not invent commands.

Do not claim successful verification without executing the relevant checks.

---

## 22. Final Engineering Principles

1. Understand before changing.
2. Reuse before creating.
3. Follow feature boundaries.
4. Keep server state in TanStack Query.
5. Respect backend contracts.
6. Maintain strict TypeScript.
7. Use MUI consistently.
8. Prioritize accessibility.
9. Preserve simulation safety.
10. Test important functionality.
11. Avoid unnecessary complexity.
12. Preserve existing behavior.

The objective is to build PayFlow Lab as a professional, reliable, maintainable fintech testing platform.

Every implementation should improve the application without introducing unnecessary complexity or compromising existing functionality.
