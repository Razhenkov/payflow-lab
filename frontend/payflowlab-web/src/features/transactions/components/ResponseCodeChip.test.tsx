import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { ResponseCodeChip } from './ResponseCodeChip'

describe('ResponseCodeChip', () => {
  it('shows the code as a labelled chip', () => {
    render(<ResponseCodeChip code="51" status="Declined" />)

    expect(screen.getByText('51')).toBeInTheDocument()
    expect(screen.getByLabelText('Response code 51')).toBeInTheDocument()
  })

  it('colours the chip by the transaction status', () => {
    const { rerender } = render(<ResponseCodeChip code="00" status="Approved" />)
    expect(screen.getByLabelText('Response code 00').className).toMatch(/colorSuccess/)

    rerender(<ResponseCodeChip code="05" status="Declined" />)
    expect(screen.getByLabelText('Response code 05').className).toMatch(/colorError/)
  })

  it('shows a dash when there is no response code', () => {
    const { container } = render(<ResponseCodeChip code={null} status="Pending" />)

    expect(container).toHaveTextContent('—')
    expect(screen.queryByLabelText(/response code/i)).not.toBeInTheDocument()
  })
})
