/**
 * Central, typed access to build-time configuration. VITE_* values end up in browser code: never put secrets here.
 */
function readApiBaseUrl(): string {
  const value = import.meta.env.VITE_API_BASE_URL?.trim()
  // Default: same origin, forwarded to the API by the Vite dev-server proxy.
  return (value || '/api').replace(/\/+$/, '')
}

export const env = {
  apiBaseUrl: readApiBaseUrl(),
} as const
