/*
 * Mirrors the backend contract of GET /api/transactions (OpenAPI: ListTransactions).
 * Enum values are serialized by name.
 */

export type TransactionStatus = 'Pending' | 'Approved' | 'Declined' | 'Failed' | 'TimedOut'

export type TransactionType = 'Purchase'

export type ProcessingOutcome = 'NotProcessed' | 'Completed' | 'CommunicationError' | 'Timeout'

/** TransactionSummaryDto: a simulated transaction as shown in lists. */
export interface TransactionSummary {
  id: string
  type: TransactionType
  status: TransactionStatus
  processingOutcome: ProcessingOutcome
  amount: number
  /** ISO 4217 code. */
  currency: string
  merchantId: string
  terminalId: string
  /** Always masked by the API, e.g. 999999******7893. */
  maskedPan: string
  merchantReference: string | null
  acquirerResponseCode: string | null
  /** ISO 8601, UTC. */
  createdAtUtc: string
  completedAtUtc: string | null
  /** Always true: PayFlow Lab only simulates payments. */
  simulated: boolean
}

/** CursorPage<T>: one page of a cursor-paged list. */
export interface CursorPage<T> {
  items: T[]
  pageSize: number
  nextCursor: string | null
  hasMore: boolean
}

export interface ListTransactionsParams {
  pageSize: number
  cursor?: string
}

/*
 * POST /api/transactions/purchases (OpenAPI: CreatePurchase).
 */

/** CreatePurchaseRequest. The card number must be a fictional simulator test card. */
export interface CreatePurchaseRequest {
  merchantId: string
  terminalId: string
  amount: number
  currency: string
  cardNumber: string
  merchantReference?: string
}

export type TransactionEventType =
  | 'TransactionCreated'
  | 'AuthorizationRequested'
  | 'AcquirerResponseReceived'
  | 'TransactionApproved'
  | 'TransactionDeclined'
  | 'TransactionFailed'
  | 'TransactionTimedOut'

/** AcquirerResponseDto. */
export interface AcquirerResponse {
  responseCode: string
  message: string
  authorizationCode: string | null
}

/** TransactionEventDto. */
export interface TransactionEvent {
  type: TransactionEventType
  /** ISO 8601, UTC. */
  occurredAtUtc: string
  description: string
}

/** TransactionDto: the full view of one simulated transaction. */
export interface TransactionDetails extends Omit<TransactionSummary, 'acquirerResponseCode'> {
  acquirerResponse: AcquirerResponse | null
  events: TransactionEvent[]
}
