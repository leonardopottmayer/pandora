/** One row of a key's usage log. */
export interface ApiKeyRequest {
  method: string
  operation: string
  status: number
  durationMs: number
  ip: string | null
  userAgent: string | null
  occurredAt: string
}

/** `errors` = 4xx and 5xx; `denied` = 403 (a permission the key or its owner lacks). */
export type ApiKeyRequestStatus = 'errors' | 'denied'
