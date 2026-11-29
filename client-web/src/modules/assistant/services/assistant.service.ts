import { apiClient } from '@/lib/api/client'
import type {
  AssistantProfile,
  AssistantUsage,
  AssistantProvider,
  InterpretResult,
  Invocation,
  InvocationResult,
  ReachabilityResult,
} from '../models'

const BASE = '/api/v1.0/assistant'

export async function getProfile(): Promise<AssistantProfile> {
  const { data } = await apiClient.get<AssistantProfile>(`${BASE}/profile`)
  return data
}

export async function saveProfile(profile: AssistantProfile): Promise<void> {
  await apiClient.post(`${BASE}/profile`, profile)
}

export async function getUsage(): Promise<AssistantUsage> {
  const { data } = await apiClient.get<AssistantUsage>(`${BASE}/usage`)
  return data
}

export async function listProviders(): Promise<AssistantProvider[]> {
  const { data } = await apiClient.get<AssistantProvider[]>(`${BASE}/providers`)
  return data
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
  return data
}

/** Interprets one sentence and, when it maps cleanly to a command, executes it inline. */
export async function interpret(text: string, conversationId?: string): Promise<InterpretResult> {
  const { data } = await apiClient.post<InterpretResult>(`${BASE}/interpret`, {
    text,
    conversationId: conversationId ?? null,
  })
  return data
}

/** Interprets a voice note: transcribed first, then run like a typed sentence. */
export async function interpretAudio(audio: Blob, conversationId?: string): Promise<InterpretResult> {
  const formData = new FormData()
  formData.append('audio', audio, 'voice.wav')
  if (conversationId) formData.append('conversationId', conversationId)

  const { data } = await apiClient.post<InterpretResult>(`${BASE}/interpret/audio`, formData, {
    headers: { 'Content-Type': 'multipart/form-data' },
  })
  return data
}

/** Runs a tool call that was held for confirmation. */
export async function confirmInvocation(id: string): Promise<InvocationResult> {
  const { data } = await apiClient.post<InvocationResult>(`${BASE}/invocations/${id}/confirm`)
  return data
}

/** Declines a tool call that was held for confirmation. */
export async function cancelInvocation(id: string): Promise<InvocationResult> {
  const { data } = await apiClient.post<InvocationResult>(`${BASE}/invocations/${id}/cancel`)
  return data
}

/** The user's recent interpretations — the audit trail. */
export async function listInvocations(limit = 50): Promise<Invocation[]> {
  const { data } = await apiClient.get<Invocation[]>(`${BASE}/invocations`, { params: { limit } })
  return data
}
