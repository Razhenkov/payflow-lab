import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { listTransactions } from './api/transactions.api'
import type { ListTransactionsParams } from './types/transaction.types'

export const TRANSACTIONS_PAGE_SIZE = 20

export const transactionKeys = {
  all: ['transactions'] as const,
  lists: () => [...transactionKeys.all, 'list'] as const,
  list: (params: ListTransactionsParams) => [...transactionKeys.lists(), params] as const,
}

/** One page of transactions. Keeps showing the previous page while the next one loads. */
export function useTransactionsPage(cursor: string | undefined) {
  const params: ListTransactionsParams = { pageSize: TRANSACTIONS_PAGE_SIZE, cursor }

  return useQuery({
    queryKey: transactionKeys.list(params),
    queryFn: ({ signal }) => listTransactions(params, signal),
    placeholderData: keepPreviousData,
  })
}
