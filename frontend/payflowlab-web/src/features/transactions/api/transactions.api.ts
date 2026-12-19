import { getJson } from '../../../lib/apiClient'
import type { CursorPage, ListTransactionsParams, TransactionSummary } from '../types/transaction.types'

export function listTransactions(
  params: ListTransactionsParams,
  signal?: AbortSignal,
): Promise<CursorPage<TransactionSummary>> {
  return getJson<CursorPage<TransactionSummary>>('/transactions', {
    query: { pageSize: params.pageSize, cursor: params.cursor },
    signal,
  })
}
