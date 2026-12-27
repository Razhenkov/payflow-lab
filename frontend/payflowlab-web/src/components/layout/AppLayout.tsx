import AppBar from '@mui/material/AppBar'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Chip from '@mui/material/Chip'
import Container from '@mui/material/Container'
import Toolbar from '@mui/material/Toolbar'
import Typography from '@mui/material/Typography'
import { NavLink, Outlet } from 'react-router'

const navItems = [
  // `end` so /transactions isn't also marked active on /transactions/new.
  { to: '/transactions', label: 'Transactions', end: true },
  { to: '/transactions/new', label: 'Simulate purchase', end: false },
]

export function AppLayout() {
  return (
    <Box sx={{ minHeight: '100vh', bgcolor: 'background.default' }}>
      <AppBar position="static" elevation={0}>
        <Toolbar sx={{ gap: 1.5, flexWrap: 'wrap', py: { xs: 1, sm: 0 } }}>
          <Typography variant="h6" component="span" sx={{ fontWeight: 600 }}>
            PayFlow Lab
          </Typography>
          <Chip label="Simulator" size="small" sx={{ bgcolor: 'primary.light', color: 'primary.contrastText' }} />
          <Box component="nav" aria-label="Main" sx={{ display: 'flex', gap: 0.5, ml: { sm: 2 } }}>
            {navItems.map((item) => (
              <Button
                key={item.to}
                component={NavLink}
                to={item.to}
                end={item.end}
                color="inherit"
                sx={{
                  opacity: 0.85,
                  '&.active': { opacity: 1, bgcolor: 'rgba(255, 255, 255, 0.16)' },
                }}
              >
                {item.label}
              </Button>
            ))}
          </Box>
        </Toolbar>
      </AppBar>
      <Container component="main" maxWidth="xl" sx={{ py: { xs: 2, md: 4 } }}>
        <Outlet />
      </Container>
    </Box>
  )
}
