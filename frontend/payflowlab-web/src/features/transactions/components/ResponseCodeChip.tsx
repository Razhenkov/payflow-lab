import Chip, { type ChipProps } from '@mui/material/Chip'
import type { TransactionStatus } from '../types/transaction.types'

// Colour follows the transaction's status (what the backend decided), not a client-side code table,
// so the frontend doesn't invent response-code semantics. The code text carries the meaning.
const colorByStatus: Record<TransactionStatus, ChipProps['color']> = {
  Approved: 'success',
  Declined: 'error',
  Pending: 'default',
  Failed: 'warning',
  TimedOut: 'warning',
}

interface ResponseCodeChipProps {
  code: string | null
  status: TransactionStatus
}

export function ResponseCodeChip({ code, status }: ResponseCodeChipProps) {
  if (code === null) return <>—</>

  return (
    <Chip
      size="small"
      variant="outlined"
      label={code}
      color={colorByStatus[status]}
      aria-label={`Response code ${code}`}
      sx={{ fontFamily: 'monospace', fontWeight: 600, minWidth: 40 }}
    />
  )
}
