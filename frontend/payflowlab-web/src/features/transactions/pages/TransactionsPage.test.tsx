import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { renderRoute } from '../../../test/renderWithProviders'
import type { CursorPage, TransactionSummary } from '../types/transaction.types'

function transaction(overrides: Partial<TransactionSummary> = {}): TransactionSummary {
  return {
    id: crypto.randomUUID(),
    type: 'Purchase',
    status: 'Approved',
    processingOutcome: 'Completed',
    amount: 25.5,
    currency: 'EUR',
    merchantId: 'MERCH-001',
    terminalId: 'TERM-0001',
    maskedPan: '999999******7893',
    merchantReference: 'ORDER-1',
    acquirerResponseCode: '00',
    createdAtUtc: '2026-12-18T10:30:00Z',
    completedAtUtc: '2026-12-18T10:30:01Z',
    simulated: true,
    ...overrides,
  }
}

function page(items: TransactionSummary[], nextCursor: string | null = null): CursorPage<TransactionSummary> {
  return { items, pageSize: 20, nextCursor, hasMore: nextCursor !== null }
}

/** Responds to GET /api/transactions by cursor; unknown cursors fail the test. */
function mockTransactionsApi(pagesByCursor: Record<string, CursorPage<TransactionSummary> | Response>) {
  const fetchMock = vi.fn(async (input: RequestInfo | URL) => {
    const url = new URL(String(input), 'http://localhost')
    const key = url.searchParams.get('cursor') ?? 'first'
    const response = pagesByCursor[key]
    if (response === undefined) throw new Error(`Unexpected request: ${url.pathname}${url.search}`)
    return response instanceof Response ? response.clone() : Response.json(response)
  })
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

function requestedCursors(fetchMock: ReturnType<typeof mockTransactionsApi>): (string | null)[] {
  return fetchMock.mock.calls.map(([input]) => new URL(String(input), 'http://localhost').searchParams.get('cursor'))
}

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('TransactionsPage', () => {
  it('redirects / to /transactions', async () => {
    mockTransactionsApi({ first: page([]) })

    const { router } = renderRoute('/')

    await waitFor(() => expect(router.state.location.pathname).toBe('/transactions'))
  })

  it('shows transactions from the API with formatted values and the simulation notice', async () => {
    mockTransactionsApi({
      first: page([
        transaction({ merchantId: 'MERCH-A', status: 'Declined', acquirerResponseCode: '51' }),
        transaction({ merchantId: 'MERCH-B', merchantReference: null, acquirerResponseCode: null, status: 'Pending' }),
      ]),
    })

    renderRoute('/transactions')

    await screen.findByText('MERCH-A') // wait past the skeleton rows
    const table = screen.getByRole('table', { name: 'Simulated transactions' })
    const rows = within(table).getAllByRole('row')
    expect(rows).toHaveLength(3) // header + 2

    const first = within(rows[1] as HTMLElement)
    expect(first.getByText('MERCH-A')).toBeInTheDocument()
    expect(first.getByText('Declined')).toBeInTheDocument()
    expect(first.getByText('999999******7893')).toBeInTheDocument()
    expect(first.getByText('51')).toBeInTheDocument()
    expect(first.getByText(/25\.50/)).toBeInTheDocument()

    expect(within(rows[2] as HTMLElement).getByText('Pending')).toBeInTheDocument()
    expect(screen.getByText(/no real payments are processed and no money moves/i)).toBeInTheDocument()
  })

  it('shows skeleton rows while the first page loads', async () => {
    let respond: (response: Response) => void = () => {}
    vi.stubGlobal('fetch', vi.fn(() => new Promise<Response>((resolve) => (respond = resolve))))

    renderRoute('/transactions')

    const table = await screen.findByRole('table', { name: 'Simulated transactions' })
    expect(table).toHaveAttribute('aria-busy', 'true')

    respond(Response.json(page([transaction({ merchantId: 'LOADED' })])))
    expect(await screen.findByText('LOADED')).toBeInTheDocument()
    expect(table).toHaveAttribute('aria-busy', 'false')
  })

  it('shows an empty state when there are no transactions', async () => {
    mockTransactionsApi({ first: page([]) })

    renderRoute('/transactions')

    expect(await screen.findByText('No simulated transactions yet')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /next/i })).toBeDisabled()
    expect(screen.getByRole('button', { name: /previous/i })).toBeDisabled()
  })

  it('shows an error with Retry, and recovers when Retry succeeds', async () => {
    const user = userEvent.setup()
    const fetchMock = mockTransactionsApi({ first: new Response(null, { status: 503 }) })

    renderRoute('/transactions')

    const alert = await screen.findByRole('alert')
    expect(alert).toHaveTextContent('Transactions could not be loaded.')
    expect(alert).toHaveTextContent('internal error')

    fetchMock.mockImplementation(async () => Response.json(page([transaction({ merchantId: 'MERCH-OK' })])))
    await user.click(within(alert).getByRole('button', { name: 'Retry' }))

    expect(await screen.findByText('MERCH-OK')).toBeInTheDocument()
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('shows a connection message when the API is unreachable', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => Promise.reject(new TypeError('Failed to fetch'))))

    renderRoute('/transactions')

    expect(await screen.findByRole('alert')).toHaveTextContent('could not be reached')
  })

  it('pages forward with nextCursor and back to the first page', async () => {
    const user = userEvent.setup()
    const fetchMock = mockTransactionsApi({
      first: page([transaction({ merchantId: 'PAGE-1' })], 'cursor-2'),
      'cursor-2': page([transaction({ merchantId: 'PAGE-2' })]),
    })

    renderRoute('/transactions')

    expect(await screen.findByText('PAGE-1')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /previous/i })).toBeDisabled()

    await user.click(screen.getByRole('button', { name: /next/i }))

    expect(await screen.findByText('PAGE-2')).toBeInTheDocument()
    expect(screen.getByText('Page 2')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /next/i })).toBeDisabled()
    expect(requestedCursors(fetchMock)).toEqual([null, 'cursor-2'])

    await user.click(screen.getByRole('button', { name: /previous/i }))

    expect(await screen.findByText('PAGE-1')).toBeInTheDocument()
    expect(screen.getByText('Page 1')).toBeInTheDocument()
  })

  it('Refresh returns to the first page and reloads it', async () => {
    const user = userEvent.setup()
    const fetchMock = mockTransactionsApi({
      first: page([transaction({ merchantId: 'PAGE-1' })], 'cursor-2'),
      'cursor-2': page([transaction({ merchantId: 'PAGE-2' })]),
    })

    renderRoute('/transactions')
    await user.click(await screen.findByRole('button', { name: /next/i }))
    expect(await screen.findByText('PAGE-2')).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: /refresh/i }))

    expect(await screen.findByText('PAGE-1')).toBeInTheDocument()
    expect(screen.getByText('Page 1')).toBeInTheDocument()
    await waitFor(() => expect(requestedCursors(fetchMock).filter((c) => c === null).length).toBeGreaterThanOrEqual(2))
  })

  it('shows a not-found page for unknown routes', async () => {
    renderRoute('/does-not-exist')

    expect(await screen.findByRole('heading', { name: 'Page not found' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Go to transactions' })).toHaveAttribute('href', '/transactions')
  })
})
