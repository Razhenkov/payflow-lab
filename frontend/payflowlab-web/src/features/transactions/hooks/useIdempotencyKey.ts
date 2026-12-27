import { useState } from 'react'

/**
 * The Idempotency-Key for the current purchase attempt. Keep it while retrying the same request (so a retry
 * after a lost response can't create a duplicate); renew it for a new purchase. Never persisted.
 */
export function useIdempotencyKey() {
  const [key, setKey] = useState(() => crypto.randomUUID())

  return {
    key,
    /** Starts a new attempt and returns its key immediately (state updates only apply on the next render). */
    renew: (): string => {
      const next = crypto.randomUUID()
      setKey(next)
      return next
    },
  }
}
