export type ConfirmationLevel = 'strict' | 'balanced' | 'trusting'

/** How the assistant talks. Sets the tone only; the rules and confirmations are the same. */
export type PersonaStyle = 'plain' | 'witty' | 'butler' | 'sarcastic' | 'buddy'

/** How the assistant speaks of itself in gendered languages, and the voice it gets. */
export type PersonaGender = 'feminine' | 'masculine'

/** How formally it writes, from full sentences to chat-like. */
export type SpeechRegister = 'formal' | 'standard' | 'casual'

/** Whether replies are spoken. */
export type VoiceMode = 'off' | 'tts'

/** When a spoken reply plays: after every reply, or only after the user spoke. */
export type VoiceReply = 'always' | 'when-spoken'

/** A voice the assistant can speak with. */
export interface AssistantVoice {
  name: string
  gender: PersonaGender
  /** A word on its character ("firm", "warm"). */
  character: string
}

/** A user's assistant configuration. Holds no secret — the API key lives in Integrations. */
export interface AssistantProfile {
  provider: string
  /** The Integrations account whose key the chat uses; null until one is picked. */
  chatAccountId: string | null
  model: string
  isEnabled: boolean
  localeOverride: string | null
  confirmationLevel: ConfirmationLevel
  /** The name the user gives the assistant. Defaults to "Pandora". */
  assistantName: string
  personaStyle: PersonaStyle
  /** 0 never jokes, 1 rarely (the default), 2 now and then, 3 often. */
  humorLevel: number
  /** Free text about the personality; null when none. */
  personaNotes: string | null
  /** Whether tool results from each area go back to the model. Off, they go only to the user. */
  shareAgenda: boolean
  shareFinances: boolean
  shareNotes: boolean
  /** Tokens the assistant may spend per month (in the user's zone); null = no limit. */
  monthlyTokenBudget: number | null
  personaGender: PersonaGender
  speechRegister: SpeechRegister
  /** The assistant's own age, which drives its slang; null = unspecified. */
  personaAge: number | null
  /** Slang and expressions the user taught it, with their meaning. */
  slangNotes: string | null
  /** Drops and explains an expression now and then. */
  explainSlang: boolean
  voiceMode: VoiceMode
  voiceReply: VoiceReply
  /** One of the voices; null uses the default for the persona's gender. */
  voiceName: string | null
  /** How fast spoken replies play by default: 0.5, 1, 1.5 or 2 (the pitch is kept). */
  voiceSpeed: number
}

/** The assistant's usage this month, in tokens, against the budget. */
export interface AssistantUsage {
  /** "2026-11", in the user's zone. */
  month: string
  budget: number | null
  /** What counts against the budget: prompt (cached part included), output and thinking. */
  used: number
  promptTokens: number
  cachedPromptTokens: number
  completionTokens: number
  thinkingTokens: number
  /** Messages that reached the provider. */
  turns: number
  /** The user agreed to go over the budget this month. */
  overBudgetAllowed: boolean
}

/** A chat provider the assistant supports, and how many keys the user has stored for it. */
export interface AssistantProvider {
  provider: string
  displayName: string
  keyCount: number
}

/** How one interpretation ended. Mirrors the backend's InvocationStatus. */
export type InvocationStatus =
  | 'executed'
  | 'failed'
  | 'clarification'
  | 'rejected'
  | 'provider-error'
  | 'pending-confirmation'
  | 'cancelled'
  | 'expired'

/** One recorded invocation: a tool call (or the lack of one) and how it ended. Also what confirm/cancel return. */
export interface InvocationResult {
  invocationId: string
  status: InvocationStatus
  commandName: string | null
  /** The exact tool-call arguments as raw JSON, or null when the model produced none. */
  arguments: string | null
  message: string
}

/** What one /interpret call produced: one invocation per tool call (a sentence can ask for several). */
export interface InterpretResult {
  conversationId: string
  /** The whole reply; numbered per invocation when there are several. */
  message: string
  invocations: InvocationResult[]
  /** What the assistant heard when the input was a voice note; null for text. */
  transcript: string | null
}

/** What the assistant reports while a turn runs (the stream's events before the result). */
export interface AssistantStreamEvent {
  type: 'round' | 'tool' | 'delta'
  round?: number | null
  /** The tool a call ran, on a `tool` event. */
  tool?: string | null
  status?: InvocationStatus | null
  sentDomain?: string | null
  /** Text the model is writing, on a `delta` event. */
  text?: string | null
}

/** One row of the assistant's audit trail. */
export interface Invocation {
  id: string
  conversationId: string
  utterance: string
  commandName: string | null
  arguments: string | null
  status: InvocationStatus
  result: string | null
  error: string | null
  provider: string
  model: string
  latencyMs: number
  promptTokens: number
  completionTokens: number
  expiresAt: string | null
  createdAt: string
  /** False when the model's closing reply (another row of the turn) tells this result; the chat hides it. */
  shown: boolean
  /** The model's reasoning before answering, billed as output. Only on the first row of a turn. */
  thinkingTokens: number
  cachedPromptTokens: number
  /** The area whose result this call sent back to the model ("agenda" | "finances" | "notes"); null when none. */
  sentDomain: string | null
  sentItems: number | null
}

export type ReachabilityErrorKind = 'no_key' | 'rejected' | 'unreachable'

/** The outcome of a reachability probe: one minimal round-trip to the provider with the user's key. */
export interface ReachabilityResult {
  ok: boolean
  latencyMs: number
  reply: string | null
  error: string | null
  errorKind: ReachabilityErrorKind | null
}

/** The playback speeds a profile may pick. */
export const VOICE_SPEEDS = [0.5, 1, 1.5, 2]

/** A speed as the user reads it: "1,5×" in Portuguese, "1.5×" in English. */
export function speedLabel(speed: number, language: string): string {
  return `${speed.toLocaleString(language)}×`
}

/** The decimal and long fields of this module's responses, written as strings by the backend (`withNumbers`). */
export const NUMBER_FIELDS: ReadonlySet<string> = new Set([
  'cachedPromptTokens', 'completionTokens', 'latencyMs', 'promptTokens', 'thinkingTokens', 'used', 'voiceSpeed',
])
