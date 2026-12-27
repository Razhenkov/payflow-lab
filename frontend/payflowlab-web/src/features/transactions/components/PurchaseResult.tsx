import { forwardRef, type ReactNode } from 'react'
import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import List from '@mui/material/List'
import ListItem from '@mui/material/ListItem'
import ListItemText from '@mui/material/ListItemText'
import Paper from '@mui/material/Paper'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router'
import type { TransactionDetails } from '../types/transaction.types'
import { formatAmount, formatDateTime } from '../utils/format'
import { ResponseCodeChip } from './ResponseCodeChip'
import { TransactionStatusChip } from './TransactionStatusChip'

interface PurchaseResultProps {
  transaction: TransactionDetails
  replayed: boolean
  onSimulateAnother: () => void
}

function Detail({ label, value }: { label: string; value: ReactNode }) {
  return (
    <Box>
      <Typography variant="caption" color="text.secondary" component="dt">
        {label}
      </Typography>
      <Typography component="dd" sx={{ m: 0, wordBreak: 'break-all' }}>
        {value}
      </Typography>
    </Box>
  )
}

/** Outcome of a simulated purchase. Focusable so the page can move focus here after submit. */
export const PurchaseResult = forwardRef<HTMLDivElement, PurchaseResultProps>(function PurchaseResult(
  { transaction, replayed, onSimulateAnother },
  ref,
) {
  const response = transaction.acquirerResponse

  return (
    <Paper
      ref={ref}
      tabIndex={-1}
      variant="outlined"
      component="section"
      aria-labelledby="purchase-result-heading"
      sx={{ p: { xs: 2, md: 3 }, outline: 'none' }}
    >
      <Stack spacing={2}>
        <Stack direction="row" spacing={1.5} sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
          <Typography id="purchase-result-heading" variant="h2" sx={{ fontSize: '1.25rem', fontWeight: 600 }}>
            Simulation result
          </Typography>
          <TransactionStatusChip status={transaction.status} />
        </Stack>

        <Alert severity="info" role="note">
          Simulated result — no money moved.
        </Alert>
        {replayed && (
          <Alert severity="warning" role="note">
            This purchase was already submitted; the API returned the original result instead of creating a new one.
          </Alert>
        )}

        <Box
          component="dl"
          sx={{ m: 0, display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr 1fr', md: 'repeat(4, 1fr)' } }}
        >
          <Detail label="Amount" value={formatAmount(transaction.amount, transaction.currency)} />
          <Detail label="Card" value={transaction.maskedPan} />
          <Detail label="Processing outcome" value={transaction.processingOutcome} />
          <Detail
            label="Response code"
            value={<ResponseCodeChip code={response?.responseCode ?? null} status={transaction.status} />}
          />
          <Detail label="Response message" value={response?.message ?? '—'} />
          <Detail label="Authorization code" value={response?.authorizationCode ?? '—'} />
          <Detail label="Merchant reference" value={transaction.merchantReference ?? '—'} />
          <Detail label="Transaction ID" value={transaction.id} />
        </Box>

        {transaction.events.length > 0 && (
          <Box>
            <Typography variant="subtitle2" component="h3">
              Processing events
            </Typography>
            <List dense aria-label="Processing events">
              {transaction.events.map((event, index) => (
                <ListItem key={`${event.type}-${index}`} disableGutters>
                  <ListItemText
                    primary={event.description || event.type}
                    secondary={`${event.type} · ${formatDateTime(event.occurredAtUtc)}`}
                  />
                </ListItem>
              ))}
            </List>
          </Box>
        )}

        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
          <Button variant="contained" onClick={onSimulateAnother}>
            Simulate another purchase
          </Button>
          <Button component={RouterLink} to="/transactions">
            View transactions
          </Button>
        </Stack>
      </Stack>
    </Paper>
  )
})
