import { render } from '@testing-library/react'
import { QueryClient } from '@tanstack/react-query'
import { createMemoryRouter, RouterProvider } from 'react-router'
import { AppProviders } from '../app/providers/AppProviders'
import { routes } from '../app/router/routes'

/** Renders the real app routes at `path`, with a fresh query client that never retries. */
export function renderRoute(path: string) {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false, staleTime: 0 } },
  })
  const router = createMemoryRouter(routes, { initialEntries: [path] })

  const result = render(
    <AppProviders queryClient={queryClient}>
      <RouterProvider router={router} />
    </AppProviders>,
  )

  return { ...result, router, queryClient }
}
