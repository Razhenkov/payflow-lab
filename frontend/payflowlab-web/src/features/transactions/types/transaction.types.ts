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
