/**
 * Fictional test cards for the PayFlow Lab simulator. All are in the simulator BIN range 999999 and Luhn-valid;
 * none is a real card number. The backend rejects anything outside the simulator range.
 */

export const SIMULATOR_BIN = '999999'
const MIN_PAN_LENGTH = 13
const MAX_PAN_LENGTH = 19

export interface SimulatorCard {
  id: string
  number: string
  label: string
}

/** Masks like the backend: first 6 and last 4 digits visible. */
export function maskCardNumber(number: string): string {
  if (number.length < 10) return number
  return `${number.slice(0, 6)}${'*'.repeat(number.length - 10)}${number.slice(-4)}`
}

function card(id: string, number: string, name: string): SimulatorCard {
  return { id, number, label: `${name} — ${maskCardNumber(number)}` }
}

export const SIMULATOR_CARDS: readonly SimulatorCard[] = [
  card('test-card-1', '9999991234567893', 'Simulator test card 1'),
  card('test-card-2', '9999990000001236', 'Simulator test card 2'),
  card('test-card-3', '9999999999999995', 'Simulator test card 3'),
  card('test-card-short', '9999991234562', 'Simulator test card (13 digits)'),
]

export function isLuhnValid(digits: string): boolean {
  if (!/^\d+$/.test(digits)) return false

  let sum = 0
  let double = false
  for (let i = digits.length - 1; i >= 0; i--) {
    let digit = Number(digits[i])
    if (double) {
      digit *= 2
      if (digit > 9) digit -= 9
    }
    sum += digit
    double = !double
  }

  return sum % 10 === 0
}

/** Mirrors the backend rule: 13-19 digits, simulator BIN, Luhn-valid. */
export function isSimulatorCardNumber(value: string): boolean {
  return (
    /^\d+$/.test(value) &&
    value.length >= MIN_PAN_LENGTH &&
    value.length <= MAX_PAN_LENGTH &&
    value.startsWith(SIMULATOR_BIN) &&
    isLuhnValid(value)
  )
}
