import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import type { TransactionStatus } from '../types/transaction.types'
import { TransactionStatusChip } from './TransactionStatusChip'

describe('TransactionStatusChip', () => {
  it.each<[TransactionStatus, string]>([
    ['Approved', 'Approved'],
    ['Declined', 'Declined'],
    ['Pending', 'Pending'],
    ['Failed', 'Failed'],
    ['TimedOut', 'Timed out'],
  ])('shows a text label and an icon for %s', (status, label) => {
    const { container } = render(<TransactionStatusChip status={status} />)

    expect(screen.getByText(label)).toBeInTheDocument()
    expect(container.querySelector('svg')).not.toBeNull()
  })
})
