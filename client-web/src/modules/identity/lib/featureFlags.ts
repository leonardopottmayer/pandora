import { ClientProviderEvents, OpenFeature } from '@openfeature/web-sdk'
import { OFREPWebProvider } from '@openfeature/ofrep-web-provider'
import { apiClient } from '@/lib/api/client'

/**
 * Feature flags come from the backend's OFREP endpoint (`POST /api/ofrep/v1/evaluate/flags`) through
 * OpenFeature. The provider evaluates every flag once per user, keeps them, and polls for changes.
 */

/** OFREP's fetch through the API client, so a poll carries the token and refreshes it on a 401. */
async function fetchThroughApi(input: RequestInfo | URL, init?: RequestInit): Promise<Response> {
  // The provider hands over a Request it built; axios takes its URL, method and body.
  const request = new Request(input, init)
  try {
    const res = await apiClient.request({ url: request.url, method: request.method, data: await request.text() })
    return Response.json(res.data)
  } catch {
    // The client has already mapped the error (and dropped its status): the provider keeps its last flags.
    return new Response(null, { status: 503 })
  }
}

// The provider builds a Request, which needs an absolute URL: the API's, or this page's origin.
function apiBase(): string {
  return new URL('/api', apiClient.defaults.baseURL || window.location.origin).href
}

/** Starts the flags for a signed-in user, or stops them (no polling) when nobody is signed in. */
export function syncFeatureFlags(userId: string | null): void {
  if (!userId) {
    void OpenFeature.clearProviders()
    return
  }
  void OpenFeature.setProvider(
    new OFREPWebProvider({ baseUrl: apiBase(), fetchImplementation: fetchThroughApi, pollInterval: 60_000 }),
    { targetingKey: userId },
  )
}

/** Unknown hides nothing: until the flags load (or if they fail) every flag reads as on. */
export function isFlagOn(key: string): boolean {
  return OpenFeature.getClient().getBooleanValue(key, true)
}

// The snapshot for useSyncExternalStore: a new reader whenever the flags may have changed.
let reader = (key: string) => isFlagOn(key)
const listeners = new Set<() => void>()
for (const event of [ClientProviderEvents.Ready, ClientProviderEvents.ConfigurationChanged, ClientProviderEvents.ContextChanged]) {
  OpenFeature.addHandler(event, () => {
    reader = (key: string) => isFlagOn(key)
    listeners.forEach((listener) => listener())
  })
}

export function subscribeFlags(listener: () => void): () => void {
  listeners.add(listener)
  return () => listeners.delete(listener)
}

export function currentFlags(): (key: string) => boolean {
  return reader
}
