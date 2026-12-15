import { apiClient } from '@/lib/api/client'
import { setTokens } from '@/lib/api/tokenStorage'
import type { Passkey, Tokens } from '../models'

const BASE = '/api/v1/identity/passkeys'
const AUTH_BASE = '/api/v1/identity/auth'

interface Ceremony<T> {
  ceremonyId: string
  options: T
}

/** The browser can read the server's options as JSON (WebAuthn Level 3); older ones don't show passkeys at all. */
export const passkeysSupported = () =>
  typeof window !== 'undefined' &&
  typeof window.PublicKeyCredential?.parseRequestOptionsFromJSON === 'function'

export async function listPasskeys(): Promise<Passkey[]> {
  const { data } = await apiClient.get<Passkey[]>(BASE)
  return data
}

/** Password, then the browser's create sheet, then the server stores it. Null when the user closes the sheet. */
export async function addPasskey(password: string, name: string): Promise<Passkey | null> {
  const { data } = await apiClient.post<Ceremony<PublicKeyCredentialCreationOptionsJSON>>(
    `${BASE}/registration/options`,
    { password },
  )
  const credential = await create(data.options)
  if (!credential) return null
  const { data: passkey } = await apiClient.post<Passkey>(`${BASE}/registration`, {
    ceremonyId: data.ceremonyId,
    response: credential.toJSON(),
    name,
  })
  return passkey
}

export async function renamePasskey(id: string, name: string): Promise<Passkey> {
  const { data } = await apiClient.patch<Passkey>(`${BASE}/${id}`, { name })
  return data
}

export async function removePasskey(id: string, password: string): Promise<void> {
  await apiClient.delete(`${BASE}/${id}`, { data: { password } })
}

/**
 * Signs in with a passkey and stores the tokens. `conditional` waits for the user to pick one in the username
 * field's suggestions. Null when the user closes the sheet or the call is aborted.
 */
export async function signInWithPasskey(
  mediation: CredentialMediationRequirement = 'optional',
  signal?: AbortSignal,
): Promise<Tokens | null> {
  const { data } = await apiClient.post<Ceremony<PublicKeyCredentialRequestOptionsJSON>>(`${AUTH_BASE}/passkey/options`)
  let credential: PublicKeyCredential | null
  try {
    credential = (await navigator.credentials.get({
      publicKey: PublicKeyCredential.parseRequestOptionsFromJSON(data.options),
      mediation,
      signal,
    })) as PublicKeyCredential | null
  } catch (err) {
    if (cancelled(err)) return null
    throw err
  }
  if (!credential) return null
  const { data: tokens } = await apiClient.post<Tokens>(`${AUTH_BASE}/passkey`, {
    ceremonyId: data.ceremonyId,
    response: credential.toJSON(),
  })
  setTokens(tokens.accessToken, tokens.refreshToken)
  return tokens
}

async function create(options: PublicKeyCredentialCreationOptionsJSON): Promise<PublicKeyCredential | null> {
  try {
    return (await navigator.credentials.create({
      publicKey: PublicKeyCredential.parseCreationOptionsFromJSON(options),
    })) as PublicKeyCredential | null
  } catch (err) {
    if (cancelled(err)) return null
    throw err
  }
}

// The user closed the sheet (NotAllowedError) or we aborted the call (AbortError).
const cancelled = (err: unknown) =>
  err instanceof DOMException && (err.name === 'NotAllowedError' || err.name === 'AbortError')
