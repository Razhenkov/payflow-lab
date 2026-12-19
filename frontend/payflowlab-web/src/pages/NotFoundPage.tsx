import Button from '@mui/material/Button'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router'

export function NotFoundPage() {
  return (
    <Stack spacing={2} sx={{ alignItems: 'flex-start' }}>
      <Typography variant="h1">Page not found</Typography>
      <Typography color="text.secondary">The page you are looking for doesn't exist.</Typography>
      <Button variant="contained" component={RouterLink} to="/transactions">
        Go to transactions
      </Button>
    </Stack>
  )
}
