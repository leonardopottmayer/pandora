import i18n from '@/i18n'
import { baseURL, refreshAccessToken } from './api/client'
import { getAccessToken } from './api/tokenStorage'

/** One message of the server's event stream (`GET /api/v1/events`), as Tars realtime sends it. */
export interface ServerEvent {
  id: string
  type: string
  data: unknown
}

type Listener = (event: ServerEvent) => void

const URL_PATH = '/api/v1/events'
/** Wait before each reconnect: 1 s, 2 s, 5 s, then every 15 s. Reset once a connection opens. */
const BACKOFF_MS = [1000, 2000, 5000, 15000]

const listeners = new Set<Listener>()
const reconnectListeners = new Set<() => void>()
let controller: AbortController | null = null

/**
 * Splits a chunk of the text/event-stream into the `data:` payloads it completes. Returns the payloads and
 * what is left over for the next chunk. Only `data` matters: Tars repeats the id and type inside it.
 */
export function parseEventStream(buffer: string): { payloads: string[]; rest: string } {
  const blocks = buffer.replace(/\r\n/g, '\n').split('\n\n')
  const rest = blocks.pop() ?? ''
  const payloads = blocks
    .map((block) =>
      block
        .split('\n')
        .filter((line) => line.startsWith('data:'))
        .map((line) => line.slice(5).replace(/^ /, ''))
        .join('\n'),
    )
    .filter((data) => data !== '')
  return { payloads, rest }
}

async function readOnce(signal: AbortSignal, onOpen: () => void): Promise<'closed' | 'unauthorized'> {
  const token = getAccessToken()
  if (!token) return 'unauthorized'
  const response = await fetch(`${baseURL}${URL_PATH}`, {
    headers: { Authorization: `Bearer ${token}`, Accept: 'text/event-stream', 'Accept-Language': i18n.language },
    signal,
  })
  if (response.status === 401) return 'unauthorized'
  if (!response.ok || !response.body) return 'closed'
  onOpen()

  const reader = response.body.pipeThrough(new TextDecoderStream()).getReader()
  let buffer = ''
  for (;;) {
    const { value, done } = await reader.read()
    if (done) return 'closed'
    const parsed = parseEventStream(buffer + value)
    buffer = parsed.rest
    for (const payload of parsed.payloads) {
      const event = JSON.parse(payload) as ServerEvent
      listeners.forEach((listener) => listener(event))
    }
  }
}

async function run(signal: AbortSignal) {
  let attempt = 0
  let opened = false
  while (!signal.aborted) {
    let outcome: 'closed' | 'unauthorized' = 'closed'
    try {
      outcome = await readOnce(signal, () => {
        // A reconnect may have missed messages: the listeners refetch what they show.
        if (opened) reconnectListeners.forEach((listener) => listener())
        opened = true
        attempt = 0
      })
    } catch {
      if (signal.aborted) return
    }
    // The token expired (the server ends the stream at its exp): refresh and reconnect at once.
    if (outcome === 'unauthorized') {
      if (!(await refreshAccessToken())) return
      continue
    }
    await new Promise((resolve) => setTimeout(resolve, BACKOFF_MS[Math.min(attempt++, BACKOFF_MS.length - 1)]))
  }
}

/**
 * Listens to the stream while at least one listener is subscribed; the connection opens with the first and
 * closes with the last. `onReconnect` runs when the connection comes back after a drop.
 */
export function subscribeEvents(listener: Listener, onReconnect?: () => void): () => void {
  listeners.add(listener)
  if (onReconnect) reconnectListeners.add(onReconnect)
  if (!controller) {
    controller = new AbortController()
    void run(controller.signal)
  }
  return () => {
    listeners.delete(listener)
    if (onReconnect) reconnectListeners.delete(onReconnect)
    if (listeners.size === 0) {
      controller?.abort()
      controller = null
    }
  }
}
