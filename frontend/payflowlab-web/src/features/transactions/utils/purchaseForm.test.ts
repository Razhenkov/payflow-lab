import { describe, expect, it } from 'vitest'
import {
  CUSTOM_CARD,
  defaultPurchaseFormValues,
  mapApiFieldErrors,
  toCreatePurchaseRequest,
  validatePurchaseForm,
  type PurchaseFormValues,
} from './purchaseForm'

function values(overrides: Partial<PurchaseFormValues> = {}): PurchaseFormValues {
  return { ...defaultPurchaseFormValues(), amount: '25.50', ...overrides }
}

describe('validatePurchaseForm', () => {
  it('accepts the defaults with an amount', () => {
    expect(validatePurchaseForm(values())).toEqual({})
  })

  it.each([
    ['empty', ''],
    ['too long', 'A'.repeat(37)],
    ['invalid characters', 'MERCHANT 001'],
  ])('rejects a merchant ID that is %s', (_reason, merchantId) => {
    expect(validatePurchaseForm(values({ merchantId }))).toHaveProperty('merchantId')
  })

  it('accepts a GUID terminal ID', () => {
    expect(validatePurchaseForm(values({ terminalId: '783592fe-4c9f-4f01-b5a2-a1ddb96cbb54' }))).toEqual({})
  })

  it.each([
    ['', 'Enter an amount.'],
    ['abc', 'at most 2 decimal places'],
    ['1.234', 'at most 2 decimal places'],
    ['-5', 'at most 2 decimal places'],
    ['0', 'greater than zero'],
    ['1000000', 'must not exceed'],
  ])('rejects amount "%s"', (amount, message) => {
    expect(validatePurchaseForm(values({ amount })).amount).toContain(message)
  })

  it.each(['0.01', '999999.99', '12', '12.5'])('accepts amount "%s"', (amount) => {
    expect(validatePurchaseForm(values({ amount }))).toEqual({})
  })

  it('requires a valid simulator number for a custom card', () => {
    expect(validatePurchaseForm(values({ cardChoice: CUSTOM_CARD })).customCardNumber).toBeDefined()
    expect(
      validatePurchaseForm(values({ cardChoice: CUSTOM_CARD, customCardNumber: '4111111111111111' })).customCardNumber,
    ).toContain('999999')
    expect(validatePurchaseForm(values({ cardChoice: CUSTOM_CARD, customCardNumber: '9999990000000006' }))).toEqual({})
  })

  it('rejects an unknown card choice', () => {
    expect(validatePurchaseForm(values({ cardChoice: 'not-a-card' }))).toHaveProperty('cardChoice')
  })

  it('limits the merchant reference to 64 characters', () => {
    expect(validatePurchaseForm(values({ merchantReference: 'R'.repeat(64) }))).toEqual({})
    expect(validatePurchaseForm(values({ merchantReference: 'R'.repeat(65) }))).toHaveProperty('merchantReference')
  })
})

describe('toCreatePurchaseRequest', () => {
  it('maps a predefined card to its number and omits an empty reference', () => {
    expect(toCreatePurchaseRequest(values({ merchantReference: '  ' }))).toEqual({
      merchantId: '11111111-1111-7111-8111-111111111111',
      terminalId: 'TERM-001',
      amount: 25.5,
      currency: 'EUR',
      cardNumber: '9999991234567893',
    })
  })

  it('uses the custom card number and a trimmed reference', () => {
    const request = toCreatePurchaseRequest(
      values({ cardChoice: CUSTOM_CARD, customCardNumber: ' 9999990000000006 ', merchantReference: ' ORDER-1 ' }),
    )

    expect(request.cardNumber).toBe('9999990000000006')
    expect(request.merchantReference).toBe('ORDER-1')
  })
})

describe('mapApiFieldErrors', () => {
  it('maps API keys to form fields and collects the rest', () => {
    const result = mapApiFieldErrors(
      { amount: ['Amount must be greater than zero.'], 'Idempotency-Key': ['Idempotency-Key is required.'] },
      values(),
    )

    expect(result.fieldErrors).toEqual({ amount: 'Amount must be greater than zero.' })
    expect(result.otherErrors).toEqual(['Idempotency-Key is required.'])
  })

  it('shows cardNumber errors on the field the user actually used', () => {
    const errors = { cardNumber: ['Card number is not valid.'] }

    expect(mapApiFieldErrors(errors, values()).fieldErrors).toHaveProperty('cardChoice')
    expect(mapApiFieldErrors(errors, values({ cardChoice: CUSTOM_CARD })).fieldErrors).toHaveProperty('customCardNumber')
  })
})
