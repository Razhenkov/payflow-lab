import { QueryClient } from '@tanstack/react-query'
import { ApiError } from '../../lib/apiClient'

const MAX_RETRIES = 2

/** Retry network failures and server errors a couple of times; client errors (4xx) are final. */
function shouldRetry(failureCount: number, error: unknown): boolean {
  if (error instanceof ApiError && error.kind === 'http' && error.status !== null && error.status < 500) {
    return false
  }
  return failureCount < MAX_RETRIES
}

export function createQueryClient(): QueryClient {
  return new QueryClient({
    defaultOptions: {
      queries: {
        staleTime: 30_000,
        retry: shouldRetry,
        refetchOnWindowFocus: false,
      },
    },
  })
}
