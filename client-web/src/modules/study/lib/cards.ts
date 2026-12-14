import type { CardContent, CardKind, CardPrompt } from '../models'

/** The line a card is known by in lists: its front, question or prompt. */
export function cardTitle(content: CardContent | CardPrompt): string {
  const c = content as Record<string, unknown>
  return String(c.front ?? c.question ?? c.prompt ?? '')
}

/** Kinds whose review takes a typed or picked answer before the card turns over. */
export const ANSWERED_KINDS: CardKind[] = ['multiple-choice', 'short-answer', 'explain']

