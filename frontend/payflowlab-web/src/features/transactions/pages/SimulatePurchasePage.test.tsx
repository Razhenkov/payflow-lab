import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { renderRoute } from '../../../test/renderWithProviders'
import type { CreatePurchaseRequest, TransactionDetails } from '../types/transaction.types'

function transaction(overrides: Partial<TransactionDetails> = {}): TransactionDetails {
  return {
    id: '0b6f1c1e-5a1b-4d1a-9c55-2f3c0e7a9d10',
    type: 'Purchase',
    status: 'Approved',
    processingOutcome: 'Completed',
    amount: 25.5,
    currency: 'EUR',
    merchantId: '11111111-1111-7111-8111-111111111111',
    terminalId: 'TERM-001',
    maskedPan: '999999******7893',
    merchantReference: null,
    acquirerResponse: { responseCode: '00', message: 'Approved (simulated)', authorizationCode: 'A1B2C3' },
    createdAtUtc: '2026-12-19T10:00:00Z',
    completedAtUtc: '2026-12-19T10:00:01Z',
    simulated: true,
    events: [
      { type: 'TransactionCreated', occurredAtUtc: '2026-12-19T10:00:00Z', description: 'Transaction created.' },
      { type: 'TransactionApproved', occurredAtUtc: '2026-12-19T10:00:01Z', description: 'Approved by simulator.' },
    ],
    ...overrides,
  }
}

interface CapturedRequest {
  url: string
  method: string
  idempotencyKey: string | null
  body: CreatePurchaseRequest | null
}

/** Mocks fetch: each POST gets the next response; GETs (transaction list) return an empty page. */
function mockApi(...postResponses: (() => Response | Promise<Response>)[]) {
  const requests: CapturedRequest[] = []
  const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
    const method = init?.method ?? 'GET'
    if (method === 'GET') return Response.json({ items: [], pageSize: 20, nextCursor: null, hasMore: false })

    const headers = new Headers(init?.headers)
    requests.push({
      url: String(input),
      method,
      idempotencyKey: headers.get('Idempotency-Key'),
      body: typeof init?.body === 'string' ? (JSON.parse(init.body) as CreatePurchaseRequest) : null,
    })
    const next = postResponses.shift()
    if (!next) throw new Error('Unexpected POST')
    return next()
  })
  vi.stubGlobal('fetch', fetchMock)
  return requests
}

const created = (body: TransactionDetails, headers?: HeadersInit) => () =>
  Response.json(body, { status: 201, headers })

async function fillAmount(user: ReturnType<typeof userEvent.setup>, amount: string) {
  const input = screen.getByRole('textbox', { name: /amount/i })
  await user.clear(input)
  await user.type(input, amount)
}

const submitButton = () => screen.getByRole('button', { name: /run simulated purchase/i })

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('SimulatePurchasePage', () => {
  it('shows the simulator form with defaults, the safety notice and no sensitive card fields', async () => {
    mockApi()

    renderRoute('/transactions/new')

    expect(await screen.findByRole('heading', { name: 'Simulate a purchase' })).toBeInTheDocument()
    expect(screen.getByText(/never enter a real card number/i)).toBeInTheDocument()
    expect(screen.getByRole('textbox', { name: /merchant id/i })).toHaveValue('11111111-1111-7111-8111-111111111111')
    expect(screen.getByRole('textbox', { name: /terminal id/i })).toHaveValue('TERM-001')
    expect(screen.getByRole('combobox', { name: /simulator card/i })).toHaveTextContent('999999******7893')
    expect(screen.queryByLabelText(/cvv|cvc|expiry|expiration|pin|cardholder/i)).not.toBeInTheDocument()
  })

  it('blocks submission and shows field errors for invalid input', async () => {
    const user = userEvent.setup()
    const requests = mockApi()
    renderRoute('/transactions/new')

    await user.clear(await screen.findByRole('textbox', { name: /merchant id/i }))
    await user.click(submitButton())

    expect(screen.getByText('Enter an amount.')).toBeInTheDocument()
    expect(screen.getByRole('textbox', { name: /merchant id/i })).toHaveAccessibleDescription(/1-36 characters/)
    expect(requests).toHaveLength(0)
  })

  it('creates the purchase with an idempotency key and shows the simulated result', async () => {
    const user = userEvent.setup()
    const requests = mockApi(created(transaction()))
    renderRoute('/transactions/new')

    await fillAmount(user, '25.50')
    await user.type(screen.getByRole('textbox', { name: /merchant reference/i }), 'ORDER-1')
    await user.click(submitButton())

    const result = await screen.findByRole('region', { name: 'Simulation result' })
    expect(requests).toHaveLength(1)
    expect(requests[0]?.url).toBe('/api/transactions/purchases')
    expect(requests[0]?.idempotencyKey).toMatch(/^[0-9a-f-]{36}$/)
    expect(requests[0]?.body).toEqual({
      merchantId: '11111111-1111-7111-8111-111111111111',
      terminalId: 'TERM-001',
      amount: 25.5,
      currency: 'EUR',
      cardNumber: '9999991234567893',
      merchantReference: 'ORDER-1',
    })

    expect(within(result).getByText('Approved')).toBeInTheDocument()
    expect(within(result).getByText('Simulated result — no money moved.')).toBeInTheDocument()
    expect(within(result).getByText('A1B2C3')).toBeInTheDocument()
    expect(within(result).getByText('999999******7893')).toBeInTheDocument()
    expect(within(within(result).getByRole('list', { name: 'Processing events' })).getAllByRole('listitem')).toHaveLength(2)
    expect(result).toHaveFocus()
    // The full card number is never shown after submission.
    expect(screen.queryByText('9999991234567893')).not.toBeInTheDocument()
  })

  it('shows a declined simulation as a result, not as an error', async () => {
    const user = userEvent.setup()
    mockApi(
      created(
        transaction({
          status: 'Declined',
          acquirerResponse: { responseCode: '51', message: 'Insufficient funds (simulated)', authorizationCode: null },
        }),
      ),
    )
    renderRoute('/transactions/new')

    await fillAmount(user, '5000')
    await user.click(submitButton())

    const result = await screen.findByRole('region', { name: 'Simulation result' })
    expect(within(result).getByText('Declined')).toBeInTheDocument()
    expect(within(result).getByText('51')).toBeInTheDocument()
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('says so when the API replays an earlier purchase', async () => {
    const user = userEvent.setup()
    mockApi(() => Response.json(transaction(), { status: 200, headers: { 'Idempotent-Replayed': 'true' } }))
    renderRoute('/transactions/new')

    await fillAmount(user, '25.50')
    await user.click(submitButton())

    expect(await screen.findByText(/already submitted/i)).toBeInTheDocument()
  })

  it('shows API validation errors under the matching fields and keeps the input', async () => {
    const user = userEvent.setup()
    mockApi(() =>
      Response.json(
        {
          title: 'One or more validation errors occurred.',
          status: 400,
          errors: { amount: ['Amount must not exceed 999999.99.'], 'Idempotency-Key': ['Key is invalid.'] },
        },
        { status: 400 },
      ),
    )
    renderRoute('/transactions/new')

    await fillAmount(user, '25.50')
    await user.click(submitButton())

    expect(await screen.findByText('Amount must not exceed 999999.99.')).toBeInTheDocument()
    expect(screen.getByRole('alert')).toHaveTextContent('Key is invalid.')
    expect(screen.getByRole('textbox', { name: /amount/i })).toHaveValue('25.50')
  })

  it('shows a 422 merchant error under the Merchant ID field and uses a new key for the next attempt', async () => {
    const user = userEvent.setup()
    const requests = mockApi(
      () =>
        Response.json(
          {
            title: "Merchant '11111111-1111-7111-8111-111111111111' is suspended.",
            status: 422,
            errors: { merchantId: ["Merchant '11111111-1111-7111-8111-111111111111' is suspended."] },
          },
          { status: 422 },
        ),
      created(transaction()),
    )
    renderRoute('/transactions/new')

    await fillAmount(user, '25.50')
    await user.click(submitButton())

    const merchantField = screen.getByRole('textbox', { name: /merchant id/i })
    expect(await screen.findByText(/is suspended/)).toBeInTheDocument()
    expect(merchantField).toHaveAccessibleDescription(/is suspended/)
    expect(merchantField).toHaveAttribute('aria-invalid', 'true')
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()

    await user.click(submitButton())
    await screen.findByRole('region', { name: 'Simulation result' })
    expect(requests[1]?.idempotencyKey).not.toBe(requests[0]?.idempotencyKey)
  })

  it('retries a failed request with the same idempotency key', async () => {
    const user = userEvent.setup()
    const requests = mockApi(
      () => Promise.reject(new TypeError('Failed to fetch')),
      created(transaction()),
    )
    renderRoute('/transactions/new')

    await fillAmount(user, '25.50')
    await user.click(submitButton())

    const alert = await screen.findByRole('alert')
    expect(alert).toHaveTextContent('could not be reached')
    expect(alert).toHaveFocus()
    expect(screen.getByRole('textbox', { name: /amount/i })).toHaveValue('25.50')

    await user.click(within(alert).getByRole('button', { name: 'Retry' }))

    await screen.findByRole('region', { name: 'Simulation result' })
    expect(requests).toHaveLength(2)
    expect(requests[1]?.idempotencyKey).toBe(requests[0]?.idempotencyKey)
  })

  it('uses a new idempotency key when the form is changed after a failure', async () => {
    const user = userEvent.setup()
    const requests = mockApi(() => new Response(null, { status: 503 }), created(transaction()))
    renderRoute('/transactions/new')

    await fillAmount(user, '25.50')
    await user.click(submitButton())
    await screen.findByRole('alert')

    await fillAmount(user, '30')
    await user.click(submitButton())

    await screen.findByRole('region', { name: 'Simulation result' })
    expect(requests[1]?.idempotencyKey).not.toBe(requests[0]?.idempotencyKey)
  })

  it('offers a retry with a new key on a 409 conflict', async () => {
    const user = userEvent.setup()
    const requests = mockApi(
      () => Response.json({ title: 'Conflict.', status: 409 }, { status: 409 }),
      created(transaction()),
    )
    renderRoute('/transactions/new')

    await fillAmount(user, '25.50')
    await user.click(submitButton())

    const alert = await screen.findByRole('alert')
    expect(alert).toHaveTextContent(/already used for a different purchase/i)
    await user.click(within(alert).getByRole('button', { name: /retry with a new key/i }))

    await screen.findByRole('region', { name: 'Simulation result' })
    expect(requests[1]?.idempotencyKey).not.toBe(requests[0]?.idempotencyKey)
  })

  it('disables the submit button while the request is running', async () => {
    const user = userEvent.setup({ pointerEventsCheck: 0 }) // allow clicking the disabled button
    let respond: (response: Response) => void = () => {}
    const requests = mockApi(() => new Promise<Response>((resolve) => (respond = resolve)))
    renderRoute('/transactions/new')

    await fillAmount(user, '25.50')
    await user.click(submitButton())

    await waitFor(() => expect(submitButton()).toBeDisabled())
    await user.click(submitButton())
    expect(requests).toHaveLength(1)

    respond(Response.json(transaction(), { status: 201 }))
    await screen.findByRole('region', { name: 'Simulation result' })
  })

  it('"Simulate another purchase" starts a new attempt with a new key and keeps the merchant setup', async () => {
    const user = userEvent.setup()
    const requests = mockApi(created(transaction()), created(transaction({ id: 'second' })))
    renderRoute('/transactions/new')

    await user.clear(await screen.findByRole('textbox', { name: /merchant id/i }))
    await user.type(screen.getByRole('textbox', { name: /merchant id/i }), 'SHOP-42')
    await fillAmount(user, '25.50')
    await user.click(submitButton())
    await user.click(await screen.findByRole('button', { name: 'Simulate another purchase' }))

    expect(screen.getByRole('textbox', { name: /merchant id/i })).toHaveValue('SHOP-42')
    expect(screen.getByRole('textbox', { name: /amount/i })).toHaveValue('')

    await fillAmount(user, '10')
    await user.click(submitButton())

    await screen.findByRole('region', { name: 'Simulation result' })
    expect(requests).toHaveLength(2)
    expect(requests[1]?.idempotencyKey).not.toBe(requests[0]?.idempotencyKey)
  })

  it('accepts a valid custom simulator card', async () => {
    const user = userEvent.setup()
    const requests = mockApi(created(transaction()))
    renderRoute('/transactions/new')

    await user.click(await screen.findByRole('combobox', { name: /simulator card/i }))
    await user.click(screen.getByRole('option', { name: /custom simulator card/i }))
    const cardInput = screen.getByRole('textbox', { name: /simulator card number/i })
    expect(cardInput).toHaveAttribute('autocomplete', 'off')

    await user.type(cardInput, '4111111111111111')
    await fillAmount(user, '25.50')
    await user.click(submitButton())
    expect(screen.getByText(/use a simulator card/i)).toBeInTheDocument()
    expect(requests).toHaveLength(0)

    await user.clear(cardInput)
    await user.type(cardInput, '9999990000000006')
    await user.click(submitButton())

    await screen.findByRole('region', { name: 'Simulation result' })
    expect(requests[0]?.body?.cardNumber).toBe('9999990000000006')
  })
})

describe('navigation', () => {
  it('links between the transactions list and the purchase simulator', async () => {
    const user = userEvent.setup()
    mockApi()
    const { router } = renderRoute('/transactions')

    const nav = await screen.findByRole('navigation', { name: 'Main' })
    expect(within(nav).getByRole('link', { name: 'Transactions' })).toHaveAttribute('aria-current', 'page')

    await user.click(within(nav).getByRole('link', { name: 'Simulate purchase' }))

    expect(router.state.location.pathname).toBe('/transactions/new')
    expect(within(nav).getByRole('link', { name: 'Simulate purchase' })).toHaveAttribute('aria-current', 'page')
    expect(within(nav).getByRole('link', { name: 'Transactions' })).not.toHaveAttribute('aria-current')
  })
})
