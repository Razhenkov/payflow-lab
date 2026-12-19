import { describe, expect, it } from 'vitest'
import { formatAmount, formatDateTime } from './format'

describe('formatAmount', () => {
  it.each([
    [25.5, 'EUR', '€25.50'],
    [1000, 'USD', 'US$1,000.00'],
    [0.99, 'GBP', '£0.99'],
  ])('formats %s %s', (amount, currency, expected) => {
    expect(formatAmount(amount, currency, 'en-GB')).toBe(expected)
  })

  it('falls back to "amount CODE" for an unknown currency code', () => {
    expect(formatAmount(12.3, 'NOT-A-CODE', 'en-GB')).toBe('12.30 NOT-A-CODE')
  })
})

describe('formatDateTime', () => {
  it('formats a UTC timestamp in the requested time zone', () => {
    expect(formatDateTime('2026-12-18T10:30:15.123456Z', 'en-GB', 'UTC')).toBe('18 Dec 2026, 10:30:15')
  })

  it('converts to the given time zone', () => {
    expect(formatDateTime('2026-12-18T23:30:00Z', 'en-GB', 'Europe/Sofia')).toBe('19 Dec 2026, 01:30:00')
  })

  it('returns the input unchanged when it is not a date', () => {
    expect(formatDateTime('not-a-date', 'en-GB', 'UTC')).toBe('not-a-date')
  })
})
