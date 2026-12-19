import type { ReactElement } from 'react'
import Chip, { type ChipProps } from '@mui/material/Chip'
import CancelOutlined from '@mui/icons-material/CancelOutlined'
import CheckCircleOutlined from '@mui/icons-material/CheckCircleOutlined'
import ErrorOutlined from '@mui/icons-material/ErrorOutlined'
import HourglassEmpty from '@mui/icons-material/HourglassEmpty'
import TimerOutlined from '@mui/icons-material/TimerOutlined'
import type { TransactionStatus } from '../types/transaction.types'

interface StatusPresentation {
  label: string
  icon: ReactElement
  color: ChipProps['color']
}

// Label and icon carry the meaning; colour only reinforces it.
const statusPresentation: Record<TransactionStatus, StatusPresentation> = {
  Approved: { label: 'Approved', icon: <CheckCircleOutlined />, color: 'success' },
  Declined: { label: 'Declined', icon: <CancelOutlined />, color: 'error' },
  Pending: { label: 'Pending', icon: <HourglassEmpty />, color: 'default' },
  Failed: { label: 'Failed', icon: <ErrorOutlined />, color: 'warning' },
  TimedOut: { label: 'Timed out', icon: <TimerOutlined />, color: 'warning' },
}

interface TransactionStatusChipProps {
  status: TransactionStatus
}

export function TransactionStatusChip({ status }: TransactionStatusChipProps) {
  const { label, icon, color } = statusPresentation[status]

  return <Chip size="small" variant="outlined" icon={icon} label={label} color={color} />
}
