import { getJson, postJson } from '../../../lib/apiClient'
import type {
  CreatePurchaseRequest,
  CursorPage,
  ListTransactionsParams,
  TransactionDetails,
  TransactionSummary,
} from '../types/transaction.types'

export const IDEMPOTENCY_KEY_HEADER = 'Idempotency-Key'
const IDEMPOTENT_REPLAYED_HEADER = 'Idempotent-Replayed'

export function listTransactions(
  params: ListTransactionsParams,
  signal?: AbortSignal,
): Promise<CursorPage<TransactionSummary>> {
  return getJson<CursorPage<TransactionSummary>>('/transactions', {
    query: { pageSize: params.pageSize, cursor: params.cursor },
    signal,
  })
}

export interface CreatePurchaseResult {
  transaction: TransactionDetails
  /** True when the API returned an earlier purchase for the same idempotency key instead of creating one. */
  replayed: boolean
}

export async function createPurchase(
  request: CreatePurchaseRequest,
  idempotencyKey: string,
): Promise<CreatePurchaseResult> {
  const { data, response } = await postJson<TransactionDetails>('/transactions/purchases', request, {
    headers: { [IDEMPOTENCY_KEY_HEADER]: idempotencyKey },
  })

  return {
    transaction: data,
    replayed: response.headers.get(IDEMPOTENT_REPLAYED_HEADER) === 'true',
  }
}
