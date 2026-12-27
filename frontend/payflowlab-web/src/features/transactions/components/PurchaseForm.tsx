import type { FormEvent } from 'react'
import Button from '@mui/material/Button'
import MenuItem from '@mui/material/MenuItem'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import PlayArrow from '@mui/icons-material/PlayArrow'
import {
  CUSTOM_CARD,
  SUPPORTED_CURRENCIES,
  type PurchaseFormErrors,
  type PurchaseFormField,
  type PurchaseFormValues,
} from '../utils/purchaseForm'
import { SIMULATOR_CARDS } from '../utils/simulatorCards'

interface PurchaseFormProps {
  values: PurchaseFormValues
  errors: PurchaseFormErrors
  submitting: boolean
  onChange: (field: PurchaseFormField, value: string) => void
  onSubmit: () => void
}

export function PurchaseForm({ values, errors, submitting, onChange, onSubmit }: PurchaseFormProps) {
  const handleSubmit = (event: FormEvent) => {
    event.preventDefault()
    if (!submitting) onSubmit()
  }

  const field = (name: PurchaseFormField, helperText?: string) => ({
    id: `purchase-${name}`,
    name,
    value: values[name],
    error: errors[name] !== undefined,
    helperText: errors[name] ?? helperText,
    disabled: submitting,
    onChange: (event: { target: { value: string } }) => onChange(name, event.target.value),
  })

  return (
    <Stack component="form" spacing={2.5} noValidate onSubmit={handleSubmit} aria-label="Simulated purchase">
      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
        <TextField label="Merchant ID" required fullWidth {...field('merchantId', "Letters, digits, '-' or '_' (max 36)")} />
        <TextField label="Terminal ID" required fullWidth {...field('terminalId', "Letters, digits, '-' or '_' (max 36)")} />
      </Stack>

      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
        <TextField
          label="Amount"
          required
          fullWidth
          {...field('amount', 'For example 25.50')}
          slotProps={{ htmlInput: { inputMode: 'decimal', autoComplete: 'off' } }}
        />
        <TextField label="Currency" required select fullWidth {...field('currency')}>
          {SUPPORTED_CURRENCIES.map((currency) => (
            <MenuItem key={currency} value={currency}>
              {currency}
            </MenuItem>
          ))}
        </TextField>
      </Stack>

      <TextField
        label="Simulator card"
        required
        select
        fullWidth
        {...field('cardChoice', 'Fictional test cards only')}
      >
        {SIMULATOR_CARDS.map((card) => (
          <MenuItem key={card.id} value={card.id}>
            {card.label}
          </MenuItem>
        ))}
        <MenuItem value={CUSTOM_CARD}>Custom simulator card…</MenuItem>
      </TextField>

      {values.cardChoice === CUSTOM_CARD && (
        <TextField
          label="Simulator card number"
          required
          fullWidth
          {...field('customCardNumber', '13-19 digits starting with 999999. Never enter a real card number.')}
          // autoComplete off so browsers don't offer saved real cards.
          slotProps={{ htmlInput: { inputMode: 'numeric', autoComplete: 'off', spellCheck: false } }}
        />
      )}

      <TextField label="Merchant reference" fullWidth {...field('merchantReference', 'Optional, max 64 characters')} />

      <Button
        type="submit"
        variant="contained"
        size="large"
        startIcon={<PlayArrow />}
        loading={submitting}
        loadingPosition="start"
        sx={{ alignSelf: 'flex-start' }}
      >
        Run simulated purchase
      </Button>
    </Stack>
  )
}
