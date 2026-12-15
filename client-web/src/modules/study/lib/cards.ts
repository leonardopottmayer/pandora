import type { CardContent, CardKind, CardPrompt, SourcePageDto, TopicSourceDto } from '../models'

/** The line a card is known by in lists: its front, question or prompt. */
export function cardTitle(content: CardContent | CardPrompt): string {
  const c = content as Record<string, unknown>
  return String(c.front ?? c.question ?? c.prompt ?? '')
}

/** Kinds whose review takes a typed or picked answer before the card turns over. */
export const ANSWERED_KINDS: CardKind[] = ['multiple-choice', 'short-answer', 'explain']


/** The answer side in one line, to judge a draft without opening it. */
export function cardAnswer(content: CardContent): string {
  const c = content as unknown as Record<string, unknown>
  if (typeof c.back === 'string') return c.back
  if (Array.isArray(c.options) && Array.isArray(c.correct)) return (c.correct as number[]).map((i) => (c.options as string[])[i]).join(' · ')
  if (typeof c.answer === 'string') return c.answer
  if (Array.isArray(c.keyPoints)) return (c.keyPoints as string[]).join(' · ')
  return ''
}

/** Every page the sources cover, once, in source order. */
export function sourcePages(sources: TopicSourceDto[] | undefined): SourcePageDto[] {
  const seen = new Map<string, SourcePageDto>()
  for (const source of sources ?? []) for (const page of source.pages) if (!seen.has(page.pageId)) seen.set(page.pageId, page)
  return [...seen.values()]
}
