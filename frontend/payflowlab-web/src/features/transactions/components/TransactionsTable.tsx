import Table from '@mui/material/Table'
import TableBody from '@mui/material/TableBody'
import TableCell from '@mui/material/TableCell'
import TableContainer from '@mui/material/TableContainer'
import TableHead from '@mui/material/TableHead'
import TableRow from '@mui/material/TableRow'
import Skeleton from '@mui/material/Skeleton'
import type { TransactionSummary } from '../types/transaction.types'
import { formatAmount, formatDateTime } from '../utils/format'
import { ResponseCodeChip } from './ResponseCodeChip'
import { TransactionStatusChip } from './TransactionStatusChip'

// Less important columns are hidden on small screens; the rest scroll horizontally inside the container.
const hideOnSmall = { display: { xs: 'none', md: 'table-cell' } } as const

const EMPTY = '—'

const columns = [
  { key: 'created', label: 'Created' },
  { key: 'status', label: 'Status' },
  { key: 'type', label: 'Type', sx: hideOnSmall },
  { key: 'amount', label: 'Amount', align: 'right' as const },
  { key: 'merchant', label: 'Merchant' },
  { key: 'terminal', label: 'Terminal', sx: hideOnSmall },
  { key: 'card', label: 'Card' },
  { key: 'response', label: 'Response code', sx: hideOnSmall },
  { key: 'reference', label: 'Reference', sx: hideOnSmall },
]

interface TransactionsTableProps {
  transactions: TransactionSummary[]
  /** Show placeholder rows instead of data (initial load). */
  loading?: boolean
  loadingRows?: number
}

export function TransactionsTable({ transactions, loading = false, loadingRows = 5 }: TransactionsTableProps) {
  return (
    <TableContainer sx={{ overflowX: 'auto' }}>
      <Table size="small" aria-label="Simulated transactions" aria-busy={loading}>
        <TableHead>
          <TableRow>
            {columns.map((column) => (
              <TableCell key={column.key} align={column.align} sx={column.sx}>
                {column.label}
              </TableCell>
            ))}
          </TableRow>
        </TableHead>
        <TableBody>
          {loading
            ? Array.from({ length: loadingRows }, (_, row) => (
                <TableRow key={row}>
                  {columns.map((column) => (
                    <TableCell key={column.key} sx={column.sx}>
                      <Skeleton variant="text" />
                    </TableCell>
                  ))}
                </TableRow>
              ))
            : transactions.map((transaction) => (
                <TableRow key={transaction.id} hover>
                  <TableCell sx={{ whiteSpace: 'nowrap' }}>{formatDateTime(transaction.createdAtUtc)}</TableCell>
                  <TableCell>
                    <TransactionStatusChip status={transaction.status} />
                  </TableCell>
                  <TableCell sx={hideOnSmall}>{transaction.type}</TableCell>
                  <TableCell align="right" sx={{ whiteSpace: 'nowrap', fontVariantNumeric: 'tabular-nums' }}>
                    {formatAmount(transaction.amount, transaction.currency)}
                  </TableCell>
                  <TableCell sx={{ wordBreak: 'break-all' }}>{transaction.merchantId}</TableCell>
                  <TableCell sx={{ ...hideOnSmall, wordBreak: 'break-all' }}>{transaction.terminalId}</TableCell>
                  <TableCell sx={{ whiteSpace: 'nowrap', fontFamily: 'monospace' }}>{transaction.maskedPan}</TableCell>
                  <TableCell sx={hideOnSmall}>
                    <ResponseCodeChip code={transaction.acquirerResponseCode} status={transaction.status} />
                  </TableCell>
                  <TableCell sx={hideOnSmall}>{transaction.merchantReference ?? EMPTY}</TableCell>
                </TableRow>
              ))}
        </TableBody>
      </Table>
    </TableContainer>
  )
}
