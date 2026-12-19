import { afterEach, describe, expect, it, vi } from 'vitest'
import { ApiError, describeError, getJson } from './apiClient'

function mockFetch(implementation: () => Promise<Response>) {
  const fetchMock = vi.fn(implementation)
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('getJson', () => {
  it('requests the API base URL with query parameters and returns the JSON body', async () => {
    const fetchMock = mockFetch(async () => Response.json({ ok: true }))

    const result = await getJson<{ ok: boolean }>('/transactions', {
      query: { pageSize: 20, cursor: undefined, status: ['Approved', 'Declined'] },
    })

    expect(result).toEqual({ ok: true })
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/transactions?pageSize=20&status=Approved&status=Declined',
      expect.objectContaining({ method: 'GET' }),
    )
  })

  it('throws an http ApiError with the problem details', async () => {
    mockFetch(async () =>
      Response.json(
        { title: 'One or more validation errors occurred.', errors: { cursor: ['cursor is not valid.'] } },
        { status: 400 },
      ),
    )

    const error = await getJson('/transactions').catch((e: unknown) => e)

    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({
      kind: 'http',
      status: 400,
      problem: { errors: { cursor: ['cursor is not valid.'] } },
    })
  })

  it('throws a network ApiError when the API cannot be reached', async () => {
    mockFetch(async () => {
      throw new TypeError('Failed to fetch')
    })

    const error = await getJson('/transactions').catch((e: unknown) => e)

    expect(error).toMatchObject({ kind: 'network', status: null })
  })

  it('lets aborts propagate unchanged', async () => {
    mockFetch(async () => {
      throw new DOMException('Aborted', 'AbortError')
    })

    const error = await getJson('/transactions').catch((e: unknown) => e)

    expect(error).toBeInstanceOf(DOMException)
  })
})

describe('describeError', () => {
  it.each([
    [new ApiError('network', null, null, 'x'), 'could not be reached'],
    [new ApiError('http', 400, null, 'x'), 'rejected as invalid'],
    [new ApiError('http', 503, null, 'x'), 'internal error'],
    [new Error('boom'), 'Something went wrong'],
  ])('gives a friendly message', (error, expected) => {
    expect(describeError(error)).toContain(expected)
  })

  it('never exposes the raw exception message', () => {
    expect(describeError(new Error('NullReferenceException at Foo.Bar()'))).not.toContain('NullReference')
  })
})
