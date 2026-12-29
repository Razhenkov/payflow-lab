import { useEffect, useRef, useState } from 'react'
import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Paper from '@mui/material/Paper'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import ScienceOutlined from '@mui/icons-material/ScienceOutlined'
import { ApiError, describeError } from '../../../lib/apiClient'
import { PurchaseForm } from '../components/PurchaseForm'
import { PurchaseResult } from '../components/PurchaseResult'
import { useIdempotencyKey } from '../hooks/useIdempotencyKey'
import { useCreatePurchase } from '../transactions.queries'
import {
  defaultPurchaseFormValues,
  hasErrors,
  mapApiFieldErrors,
  toCreatePurchaseRequest,
  validatePurchaseForm,
  type PurchaseFormErrors,
  type PurchaseFormField,
  type PurchaseFormValues,
} from '../utils/purchaseForm'

type FormProblem =
  | { kind: 'validation'; messages: string[] }
  | { kind: 'conflict' }
  | { kind: 'retryable'; message: string }

export function SimulatePurchasePage() {
  const [values, setValues] = useState<PurchaseFormValues>(defaultPurchaseFormValues)
  const [errors, setErrors] = useState<PurchaseFormErrors>({})
  const [problem, setProblem] = useState<FormProblem | null>(null)
  const idempotency = useIdempotencyKey()
  const purchase = useCreatePurchase()
  const resultRef = useRef<HTMLDivElement>(null)
  const problemRef = useRef<HTMLDivElement>(null)

  const result = purchase.data

  // Move focus to what changed after a submit, for keyboard and screen-reader users.
  useEffect(() => {
    if (result) resultRef.current?.focus()
  }, [result])
  useEffect(() => {
    if (problem) problemRef.current?.focus()
  }, [problem])

  const submit = (idempotencyKey: string) => {
    const clientErrors = validatePurchaseForm(values)
    setErrors(clientErrors)
    if (hasErrors(clientErrors)) {
      setProblem(null)
      return
    }

    setProblem(null)
    purchase.mutate(
      { request: toCreatePurchaseRequest(values), idempotencyKey },
      {
        onSuccess: () => idempotency.renew(),
        onError: (error) => {
          if (error instanceof ApiError && (error.status === 400 || error.status === 422) && error.problem?.errors) {
            const { fieldErrors, otherErrors } = mapApiFieldErrors(error.problem.errors, values)
            setErrors(fieldErrors)
            // 400 (invalid) or 422 (e.g. unknown or suspended merchant): nothing was created, so a corrected
            // resubmit gets a new key.
            idempotency.renew()
            if (otherErrors.length > 0) setProblem({ kind: 'validation', messages: otherErrors })
          } else if (error instanceof ApiError && error.status === 409) {
            setProblem({ kind: 'conflict' })
          } else {
            // The outcome is unknown (lost response, server error): keep the key so a retry can't duplicate.
            setProblem({ kind: 'retryable', message: describeError(error) })
          }
        },
      },
    )
  }

  const handleChange = (field: PurchaseFormField, value: string) => {
    setValues((current) => ({ ...current, [field]: value }))
    setErrors((current) => {
      if (current[field] === undefined) return current
      const { [field]: _removed, ...rest } = current
      return rest
    })
    // Different values must not reuse a key from an attempt whose outcome is unknown.
    if (problem) {
      idempotency.renew()
      setProblem(null)
    }
  }

  const simulateAnother = () => {
    purchase.reset()
    setProblem(null)
    setErrors({})
    // Keep the merchant setup; clear the per-purchase fields.
    setValues((current) => ({ ...current, amount: '', merchantReference: '' }))
  }

  return (
    <Stack spacing={2} sx={{ maxWidth: 880 }}>
      <Typography variant="h1">Simulate a purchase</Typography>

      <Alert severity="info" icon={<ScienceOutlined />} role="note">
        This is a payment simulator. Use the fictional simulator test cards; never enter a real card number. No real
        payment is processed and no money moves.
      </Alert>

      {result ? (
        <PurchaseResult
          ref={resultRef}
          transaction={result.transaction}
          replayed={result.replayed}
          onSimulateAnother={simulateAnother}
        />
      ) : (
        <Paper variant="outlined" sx={{ p: { xs: 2, md: 3 } }}>
          <Stack spacing={2.5}>
            {problem && (
              <Alert
                ref={problemRef}
                tabIndex={-1}
                severity="error"
                action={
                  problem.kind === 'retryable' ? (
                    <Button color="inherit" size="small" onClick={() => submit(idempotency.key)}>
                      Retry
                    </Button>
                  ) : problem.kind === 'conflict' ? (
                    <Button color="inherit" size="small" onClick={() => submit(idempotency.renew())}>
                      Retry with a new key
                    </Button>
                  ) : undefined
                }
              >
                {problem.kind === 'retryable' && <>The purchase could not be completed. {problem.message}</>}
                {problem.kind === 'conflict' &&
                  'This idempotency key was already used for a different purchase. Retry to send it as a new purchase.'}
                {problem.kind === 'validation' && <>The purchase was rejected. {problem.messages.join(' ')}</>}
              </Alert>
            )}

            <PurchaseForm
              values={values}
              errors={errors}
              submitting={purchase.isPending}
              onChange={handleChange}
              onSubmit={() => submit(idempotency.key)}
            />
          </Stack>
        </Paper>
      )}
    </Stack>
  )
}
