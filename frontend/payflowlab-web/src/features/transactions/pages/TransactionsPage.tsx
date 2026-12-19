import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import LinearProgress from '@mui/material/LinearProgress'
import Paper from '@mui/material/Paper'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import NavigateBefore from '@mui/icons-material/NavigateBefore'
import NavigateNext from '@mui/icons-material/NavigateNext'
import Refresh from '@mui/icons-material/Refresh'
import ScienceOutlined from '@mui/icons-material/ScienceOutlined'
import { useQueryClient } from '@tanstack/react-query'
import { describeError } from '../../../lib/apiClient'
import { TransactionsTable } from '../components/TransactionsTable'
import { useCursorPagination } from '../hooks/useCursorPagination'
import { transactionKeys, useTransactionsPage } from '../transactions.queries'

export function TransactionsPage() {
  const queryClient = useQueryClient()
  const pagination = useCursorPagination()
  const { data, error, isPending, isError, isFetching, isPlaceholderData, refetch } = useTransactionsPage(
    pagination.cursor,
  )

  const refresh = () => {
    pagination.reset()
    void queryClient.invalidateQueries({ queryKey: transactionKeys.lists() })
  }

  // While the next page loads, `data` still holds the previous page, so its cursor must not be used again.
  const nextCursor = !isPlaceholderData ? data?.nextCursor : null
  const isEmpty = data !== undefined && data.items.length === 0 && pagination.pageIndex === 0

  return (
    <Stack spacing={2}>
      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} sx={{ justifyContent: 'space-between' }}>
        <Typography variant="h1">Transactions</Typography>
        <Button
          variant="outlined"
          startIcon={<Refresh />}
          onClick={refresh}
          disabled={isFetching}
          sx={{ alignSelf: { xs: 'flex-start', sm: 'center' } }}
        >
          Refresh
        </Button>
      </Stack>

      {/* A permanent notice, not an alert: role "note" keeps screen readers from announcing it as urgent. */}
      <Alert severity="info" icon={<ScienceOutlined />} role="note">
        Simulated transactions only — no real payments are processed and no money moves.
      </Alert>

      <Paper variant="outlined" sx={{ overflow: 'hidden' }}>
        {/* Reserve the bar's height so the table doesn't jump while refetching. */}
        <Box sx={{ height: 4 }}>{isFetching && !isPending && <LinearProgress aria-label="Loading transactions" />}</Box>

        {isError ? (
          <Alert
            severity="error"
            sx={{ m: 2 }}
            action={
              <Button color="inherit" size="small" onClick={() => void refetch()}>
                Retry
              </Button>
            }
          >
            Transactions could not be loaded. {describeError(error)}
          </Alert>
        ) : isEmpty ? (
          <Box sx={{ p: 4, textAlign: 'center' }}>
            <Typography variant="h6" component="p">
              No simulated transactions yet
            </Typography>
            <Typography color="text.secondary">
              Transactions appear here once a simulated purchase is created through the API.
            </Typography>
          </Box>
        ) : (
          <TransactionsTable transactions={data?.items ?? []} loading={isPending} />
        )}

        <Stack
          direction="row"
          spacing={1}
          sx={{ px: 2, py: 1.5, alignItems: 'center', justifyContent: 'flex-end', borderTop: 1, borderColor: 'divider' }}
        >
          <Typography variant="body2" color="text.secondary" sx={{ mr: 'auto' }}>
            Page {pagination.pageIndex + 1}
          </Typography>
          <Button
            startIcon={<NavigateBefore />}
            onClick={pagination.goToPrevious}
            disabled={!pagination.hasPrevious || isFetching}
          >
            Previous
          </Button>
          <Button
            endIcon={<NavigateNext />}
            onClick={() => nextCursor && pagination.goToNext(nextCursor)}
            disabled={!nextCursor || isFetching}
          >
            Next
          </Button>
        </Stack>
      </Paper>
    </Stack>
  )
}
