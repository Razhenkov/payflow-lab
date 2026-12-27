import { env } from '../app/config/env'

/** RFC 7807 problem details as returned by the PayFlow Lab API. */
export interface ProblemDetails {
  title?: string
  detail?: string
  status?: number
  code?: string
  errors?: Record<string, string[]>
}

type ApiErrorKind = 'network' | 'http'

/** A failed API call: either no response at all (network) or a non-success HTTP status. */
export class ApiError extends Error {
  readonly kind: ApiErrorKind
  readonly status: number | null
  readonly problem: ProblemDetails | null

  constructor(kind: ApiErrorKind, status: number | null, problem: ProblemDetails | null, message: string) {
    super(message)
    this.name = 'ApiError'
    this.kind = kind
    this.status = status
    this.problem = problem
  }
}

export type QueryParams = Record<string, string | number | readonly string[] | undefined>

function buildUrl(path: string, query?: QueryParams): string {
  const search = new URLSearchParams()
  for (const [key, value] of Object.entries(query ?? {})) {
    if (value === undefined) continue
    if (Array.isArray(value)) {
      for (const item of value) search.append(key, item)
    } else {
      search.append(key, String(value))
    }
  }

  const queryString = search.toString()
  return `${env.apiBaseUrl}${path}${queryString ? `?${queryString}` : ''}`
}

function isProblemDetails(value: unknown): value is ProblemDetails {
  return typeof value === 'object' && value !== null
}

async function readProblem(response: Response): Promise<ProblemDetails | null> {
  try {
    const body: unknown = await response.json()
    return isProblemDetails(body) ? body : null
  } catch {
    return null
  }
}

/** Sends a request and throws ApiError for network failures and non-success statuses. */
async function send(url: string, init: RequestInit): Promise<Response> {
  let response: Response
  try {
    response = await fetch(url, init)
  } catch (error) {
    // Let cancellations propagate untouched; TanStack Query handles them.
    if (error instanceof DOMException && error.name === 'AbortError') throw error
    throw new ApiError('network', null, null, 'The PayFlow Lab API could not be reached.')
  }

  if (!response.ok) {
    const problem = await readProblem(response)
    throw new ApiError('http', response.status, problem, problem?.title ?? `Request failed with status ${response.status}.`)
  }

  return response
}

/**
 * GET a JSON resource from the API. The response type is the backend contract (OpenAPI);
 * it is trusted rather than validated at runtime.
 */
export async function getJson<T>(path: string, options: { query?: QueryParams; signal?: AbortSignal } = {}): Promise<T> {
  const response = await send(buildUrl(path, options.query), {
    method: 'GET',
    headers: { Accept: 'application/json' },
    signal: options.signal,
  })

  return (await response.json()) as T
}

/**
 * POST a JSON body and read a JSON response. Returns the response too, for callers that need its headers.
 * The response type is the backend contract (OpenAPI); it is trusted rather than validated at runtime.
 */
export async function postJson<TResult>(
  path: string,
  body: unknown,
  options: { headers?: Record<string, string>; signal?: AbortSignal } = {},
): Promise<{ data: TResult; response: Response }> {
  const response = await send(buildUrl(path), {
    method: 'POST',
    headers: { Accept: 'application/json', 'Content-Type': 'application/json', ...options.headers },
    body: JSON.stringify(body),
    signal: options.signal,
  })

  return { data: (await response.json()) as TResult, response }
}

/** A short, user-facing explanation of an error. Never includes stack traces or raw exception text. */
export function describeError(error: unknown): string {
  if (error instanceof ApiError) {
    if (error.kind === 'network') {
      return 'The PayFlow Lab API could not be reached. Check that the backend is running.'
    }
    if (error.status === 400) {
      return 'The request was rejected as invalid.'
    }
    if (error.status === 404) {
      return 'The requested data was not found.'
    }
    if (error.status === 409) {
      return 'The request conflicts with an earlier one.'
    }
    if (error.status !== null && error.status >= 500) {
      return 'The PayFlow Lab API reported an internal error. Try again in a moment.'
    }
    return `The request failed (HTTP ${error.status ?? 'unknown'}).`
  }
  return 'Something went wrong while loading data.'
}
