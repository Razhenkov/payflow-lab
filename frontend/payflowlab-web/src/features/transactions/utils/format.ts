/** Formats an amount in its ISO 4217 currency, e.g. 25.5 EUR → "€25.50" (en-GB). */
export function formatAmount(amount: number, currency: string, locale?: string): string {
  try {
    return new Intl.NumberFormat(locale, { style: 'currency', currency }).format(amount)
  } catch {
    // Unknown currency code: still show the value instead of failing the whole table.
    return `${amount.toFixed(2)} ${currency}`
  }
}

/** Formats an ISO 8601 UTC timestamp as a local date and time. */
export function formatDateTime(isoUtc: string, locale?: string, timeZone?: string): string {
  const date = new Date(isoUtc)
  if (Number.isNaN(date.getTime())) {
    return isoUtc
  }

  return new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'medium', timeZone }).format(date)
}
