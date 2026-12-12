import { withNumbers } from '@/lib/api/numbers'
import { NUMBER_FIELDS } from '../models'
import { apiClient } from '@/lib/api/client'
import type {
  AssistantProfile,
  AssistantStreamEvent,
  AssistantUsage,
  AssistantVoice,
  AssistantProvider,
  InterpretResult,
  Invocation,
  InvocationResult,
  ReachabilityResult,
} from '../models'

const BASE = '/api/v1.0/assistant'

export async function getProfile(): Promise<AssistantProfile> {
  const { data } = await apiClient.get<AssistantProfile>(`${BASE}/profile`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function saveProfile(profile: AssistantProfile): Promise<void> {
  await apiClient.post(`${BASE}/profile`, profile)
}

export async function getUsage(): Promise<AssistantUsage> {
  const { data } = await apiClient.get<AssistantUsage>(`${BASE}/usage`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function listVoices(): Promise<AssistantVoice[]> {
  const { data } = await apiClient.get<AssistantVoice[]>(`${BASE}/voices`)
  return withNumbers(data, NUMBER_FIELDS)
}

/** Speaks a text in the assistant's voice and persona (or in `voice`, to try one). Returns the audio. */
export async function speak(text: string, voice?: string | null): Promise<Blob> {
  const { data } = await apiClient.post<Blob>(`${BASE}/speech`, { text, voice: voice ?? null }, { responseType: 'blob' })
  return withNumbers(data, NUMBER_FIELDS)
}

/** Plays audio once and frees it when done. Browsers may refuse to play without a recent user gesture. */
/** Plays audio until it ends or `signal` aborts; `onLevel` gets its loudness (0 to 1) every frame. */
export function play(audio: Blob, onLevel?: (level: number) => void, signal?: AbortSignal, speed = 1): Promise<void> {
  const url = URL.createObjectURL(audio)
  const element = new Audio(url)
  element.playbackRate = speed // browsers keep the pitch (preservesPitch) by default
  let frame = 0
  let context: AudioContext | undefined
  // With onLevel, the audio goes through an analyser that reports its loudness (0 to 1) every frame.
  if (onLevel) {
    context = new AudioContext()
    const analyser = context.createAnalyser()
    analyser.fftSize = 256
    context.createMediaElementSource(element).connect(analyser)
    analyser.connect(context.destination)
    const samples = new Uint8Array(analyser.fftSize)
    const tick = () => {
      analyser.getByteTimeDomainData(samples)
      let peak = 0
      for (const s of samples) peak = Math.max(peak, Math.abs(s - 128))
      onLevel(peak / 128)
      frame = requestAnimationFrame(tick)
    }
    tick()
  }
  return new Promise((resolve) => {
    const done = () => {
      cancelAnimationFrame(frame)
      onLevel?.(0)
      void context?.close()
      URL.revokeObjectURL(url)
      resolve()
    }
    element.onended = done
    signal?.addEventListener('abort', () => {
      element.pause()
      done()
    }, { once: true })
    element.play().catch(done)
  })
}

export async function listProviders(): Promise<AssistantProvider[]> {
  const { data } = await apiClient.get<AssistantProvider[]>(`${BASE}/providers`)
  return withNumbers(data, NUMBER_FIELDS)
}

/** Runs a reachability probe against a provider using the key of the picked account. Always resolves;
 *  the payload says whether the probe itself succeeded. */
export async function testProvider(
  provider: string,
  accountId: string | null,
  model?: string,
): Promise<ReachabilityResult> {
  const { data } = await apiClient.post<ReachabilityResult>(`${BASE}/providers/${provider}/test`, {
    accountId,
    model: model ?? null,
  })
  return withNumbers(data, NUMBER_FIELDS)
}

interface SseEvent {
  event: string
  data: unknown
}

/** The complete server-sent events at the start of `text`, and how many characters they took. */
function parseSse(text: string): { events: SseEvent[]; consumed: number } {
  const events: SseEvent[] = []
  let consumed = 0
  for (let end = text.indexOf('\n\n'); end !== -1; end = text.indexOf('\n\n', consumed)) {
    let event = 'message'
    let data = ''
    for (const line of text.slice(consumed, end).split('\n')) {
      if (line.startsWith('event:')) event = line.slice(6).trim()
      else if (line.startsWith('data:')) data += line.slice(5).trim()
    }
    if (data) events.push({ event, data: JSON.parse(data) })
    consumed = end + 2
  }
  return { events, consumed }
}

/**
 * Interprets one sentence as a stream: `onEvent` gets each step while the turn runs (rounds, tools, the
 * text as the model writes it), and the promise resolves with the turn's result.
 */
export async function interpretStream(
  text: string,
  conversationId: string | undefined,
  onEvent: (event: AssistantStreamEvent) => void,
): Promise<InterpretResult> {
  let seen = 0
  const { data } = await apiClient.post<string>(
    `${BASE}/interpret/stream`,
    { text, conversationId: conversationId ?? null },
    {
      responseType: 'text',
      onDownloadProgress: (progress) => {
        const body = (progress.event?.target as XMLHttpRequest | undefined)?.responseText
        if (!body) return
        const { events, consumed } = parseSse(body.slice(seen))
        seen += consumed
        for (const e of events) if (e.event !== 'done' && e.event !== 'error') onEvent(e.data as AssistantStreamEvent)
      },
    },
  )
  const { events } = parseSse(data)
  const done = events.find((e) => e.event === 'done')
  if (done) return done.data as InterpretResult
  const error = events.find((e) => e.event === 'error')?.data as { message?: string } | undefined
  throw new Error(error?.message ?? 'The assistant did not answer.')
}

/**
 * Speaks a text in the assistant's voice as it is generated: `onAudio` gets each piece of 16-bit mono PCM,
 * the first in about half a second. Resolves when the speech is complete; `signal` cancels it.
 */
export async function speakStream(
  text: string,
  onAudio: (pcm: Int16Array, sampleRate: number) => void,
  signal?: AbortSignal,
): Promise<void> {
  let seen = 0
  let error: { message?: string } | undefined
  const handle = (events: SseEvent[]) => {
    for (const e of events) {
      if (e.event === 'error') error = e.data as { message?: string }
      if (e.event !== 'audio') continue
      const { data, rate } = e.data as { data: string; rate: number }
      const bytes = Uint8Array.from(atob(data), (c) => c.charCodeAt(0))
      onAudio(new Int16Array(bytes.buffer, 0, bytes.length >> 1), rate)
    }
  }
  const { data } = await apiClient.post<string>(
    `${BASE}/speech/stream`,
    { text, voice: null },
    {
      responseType: 'text',
      signal,
      onDownloadProgress: (progress) => {
        const body = (progress.event?.target as XMLHttpRequest | undefined)?.responseText
        if (!body) return
        const { events, consumed } = parseSse(body.slice(seen))
        seen += consumed
        handle(events)
      },
    },
  )
  handle(parseSse(data.slice(seen)).events)
  if (error) throw new Error(error.message ?? 'The reply could not be spoken.')
}

/** Interprets a voice note: transcribed first, then run like a typed sentence. */
export async function interpretAudio(audio: Blob, conversationId?: string): Promise<InterpretResult> {
  const formData = new FormData()
  formData.append('audio', audio, 'voice.wav')
  if (conversationId) formData.append('conversationId', conversationId)

  const { data } = await apiClient.post<InterpretResult>(`${BASE}/interpret/audio`, formData, {
    headers: { 'Content-Type': 'multipart/form-data' },
  })
  return withNumbers(data, NUMBER_FIELDS)
}

/** Runs a tool call that was held for confirmation. */
export async function confirmInvocation(id: string): Promise<InvocationResult> {
  const { data } = await apiClient.post<InvocationResult>(`${BASE}/invocations/${id}/confirm`)
  return withNumbers(data, NUMBER_FIELDS)
}

/** Declines a tool call that was held for confirmation. */
export async function cancelInvocation(id: string): Promise<InvocationResult> {
  const { data } = await apiClient.post<InvocationResult>(`${BASE}/invocations/${id}/cancel`)
  return withNumbers(data, NUMBER_FIELDS)
}

/** The user's recent interpretations — the audit trail. */
export async function listInvocations(limit = 50): Promise<Invocation[]> {
  const { data } = await apiClient.get<Invocation[]>(`${BASE}/invocations`, { params: { limit } })
  return withNumbers(data, NUMBER_FIELDS)
}
