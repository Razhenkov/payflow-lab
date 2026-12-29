import type { CreatePurchaseRequest } from '../types/transaction.types'
import { isSimulatorCardNumber, SIMULATOR_CARDS } from './simulatorCards'

/** Currencies accepted by the backend (CreatePurchaseRequest: EUR, USD or GBP). */
export const SUPPORTED_CURRENCIES = ['EUR', 'USD', 'GBP'] as const
export type SupportedCurrency = (typeof SUPPORTED_CURRENCIES)[number]

export const CUSTOM_CARD = 'custom'

/** Fixed ID of the fictional merchant the API seeds in Development. */
export const DEV_SEED_MERCHANT_ID = '11111111-1111-7111-8111-111111111111'

const IDENTIFIER_PATTERN = /^[A-Za-z0-9_-]{1,36}$/
const AMOUNT_PATTERN = /^\d+(\.\d{1,2})?$/
const MAX_AMOUNT = 999_999.99
const MAX_MERCHANT_REFERENCE_LENGTH = 64

/** Raw form input; the amount stays text so partial input like "12." can be typed. */
export interface PurchaseFormValues {
  merchantId: string
  terminalId: string
  amount: string
  currency: SupportedCurrency
  /** A SimulatorCard id or CUSTOM_CARD. */
  cardChoice: string
  customCardNumber: string
  merchantReference: string
}

export type PurchaseFormField = keyof PurchaseFormValues
export type PurchaseFormErrors = Partial<Record<PurchaseFormField, string>>

export function defaultPurchaseFormValues(): PurchaseFormValues {
  return {
    // The merchant the API seeds in Development ("Simulated Coffee Shop").
    merchantId: DEV_SEED_MERCHANT_ID,
    terminalId: 'TERM-001',
    amount: '',
    currency: 'EUR',
    cardChoice: SIMULATOR_CARDS[0]?.id ?? CUSTOM_CARD,
    customCardNumber: '',
    merchantReference: '',
  }
}

/**
 * Usability checks mirroring the backend validator. The backend stays authoritative:
 * its 400 errors are always shown as well.
 */
export function validatePurchaseForm(values: PurchaseFormValues): PurchaseFormErrors {
  const errors: PurchaseFormErrors = {}

  if (!IDENTIFIER_PATTERN.test(values.merchantId)) {
    errors.merchantId = "Use 1-36 characters: letters, digits, '-' or '_'."
  }
  if (!IDENTIFIER_PATTERN.test(values.terminalId)) {
    errors.terminalId = "Use 1-36 characters: letters, digits, '-' or '_'."
  }

  const amount = values.amount.trim()
  if (amount === '') {
    errors.amount = 'Enter an amount.'
  } else if (!AMOUNT_PATTERN.test(amount)) {
    errors.amount = 'Enter a number with at most 2 decimal places, e.g. 25.50.'
  } else if (Number(amount) <= 0) {
    errors.amount = 'The amount must be greater than zero.'
  } else if (Number(amount) > MAX_AMOUNT) {
    errors.amount = 'The amount must not exceed 999,999.99.'
  }

  if (values.cardChoice === CUSTOM_CARD) {
    const number = values.customCardNumber.trim()
    if (number === '') {
      errors.customCardNumber = 'Enter a simulator card number.'
    } else if (!isSimulatorCardNumber(number)) {
      errors.customCardNumber = 'Use a simulator card: 13-19 digits starting with 999999 that pass the Luhn check.'
    }
  } else if (!SIMULATOR_CARDS.some((card) => card.id === values.cardChoice)) {
    errors.cardChoice = 'Choose a simulator test card.'
  }

  if (values.merchantReference.length > MAX_MERCHANT_REFERENCE_LENGTH) {
    errors.merchantReference = 'Use at most 64 characters.'
  }

  return errors
}

export function hasErrors(errors: PurchaseFormErrors): boolean {
  return Object.keys(errors).length > 0
}

/** Builds the API request from values that passed validation. */
export function toCreatePurchaseRequest(values: PurchaseFormValues): CreatePurchaseRequest {
  const cardNumber =
    values.cardChoice === CUSTOM_CARD
      ? values.customCardNumber.trim()
      : (SIMULATOR_CARDS.find((card) => card.id === values.cardChoice)?.number ?? '')

  const merchantReference = values.merchantReference.trim()

  return {
    merchantId: values.merchantId,
    terminalId: values.terminalId,
    amount: Number(values.amount.trim()),
    currency: values.currency,
    cardNumber,
    ...(merchantReference ? { merchantReference } : {}),
  }
}

/**
 * Maps API validation error keys (JSON field names) to form fields. Keys without a field
 * (e.g. the Idempotency-Key header) are returned separately for a form-level summary.
 */
export function mapApiFieldErrors(
  apiErrors: Record<string, string[]>,
  values: PurchaseFormValues,
): { fieldErrors: PurchaseFormErrors; otherErrors: string[] } {
  const fieldErrors: PurchaseFormErrors = {}
  const otherErrors: string[] = []

  for (const [key, messages] of Object.entries(apiErrors)) {
    const message = messages.join(' ')
    switch (key) {
      case 'merchantId':
      case 'terminalId':
      case 'amount':
      case 'currency':
      case 'merchantReference':
        fieldErrors[key] = message
        break
      case 'cardNumber':
        fieldErrors[values.cardChoice === CUSTOM_CARD ? 'customCardNumber' : 'cardChoice'] = message
        break
      default:
        otherErrors.push(message)
    }
  }

  return { fieldErrors, otherErrors }
}
