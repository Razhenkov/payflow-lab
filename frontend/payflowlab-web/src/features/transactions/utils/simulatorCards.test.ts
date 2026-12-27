import { describe, expect, it } from 'vitest'
import { isLuhnValid, isSimulatorCardNumber, maskCardNumber, SIMULATOR_CARDS } from './simulatorCards'

describe('simulator cards', () => {
  it.each(SIMULATOR_CARDS.map((card) => [card.id, card.number]))('%s is a valid simulator card', (_id, number) => {
    expect(isSimulatorCardNumber(number)).toBe(true)
  })

  it('labels cards with the masked number only', () => {
    for (const card of SIMULATOR_CARDS) {
      expect(card.label).not.toContain(card.number)
      expect(card.label).toContain(maskCardNumber(card.number))
    }
  })
})

describe('isLuhnValid', () => {
  it.each(['9999991234567893', '9999990000001236', '79927398713'])('accepts %s', (digits) => {
    expect(isLuhnValid(digits)).toBe(true)
  })

  it.each(['9999999999999999', '79927398710', '', '12a4'])('rejects %s', (digits) => {
    expect(isLuhnValid(digits)).toBe(false)
  })
})

describe('isSimulatorCardNumber', () => {
  it.each([
    ['real-network range', '4111111111111111'],
    ['fails Luhn', '9999999999999999'],
    ['too short', '999999123458'],
    ['too long', '99999912345678901234'],
    ['contains spaces', '9999 9912 3456 7893'],
  ])('rejects a number that is %s', (_reason, number) => {
    expect(isSimulatorCardNumber(number)).toBe(false)
  })

  it('accepts 13 and 19 digit simulator numbers', () => {
    expect(isSimulatorCardNumber('9999991234562')).toBe(true)
    expect(isSimulatorCardNumber('9999991234567890124')).toBe(true)
  })
})

describe('maskCardNumber', () => {
  it('keeps the first 6 and last 4 digits', () => {
    expect(maskCardNumber('9999991234567893')).toBe('999999******7893')
    expect(maskCardNumber('9999991234562')).toBe('999999***4562')
  })
})
