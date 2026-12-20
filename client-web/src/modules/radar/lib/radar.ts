import type { SourceFilters } from '../models'

export const NO_FILTERS: SourceFilters = { noShorts: false, noLives: false, minDurationSeconds: null, maxDurationSeconds: null, languages: null }

/** `1:02:03` or `4:05`, as video players show it. */
export function formatDuration(seconds: number | null | undefined): string | null {
  if (seconds == null || seconds <= 0) return null
  const h = Math.floor(seconds / 3600)
  const m = Math.floor((seconds % 3600) / 60)
  const s = String(seconds % 60).padStart(2, '0')
  return h > 0 ? `${h}:${String(m).padStart(2, '0')}:${s}` : `${m}:${s}`
}

/** The filter reason the server gives (`short`, `blocked:crypto`) as an i18n key and its value. */
export function filterReason(reason: string): { key: string; word?: string } {
  const [kind, word] = reason.split(':', 2)
  return { key: `radar.filterReasons.${kind}`, word }
}

/** Words typed as tags: trimmed, empty and repeated (case-insensitive) ones dropped. */
export function cleanWords(words: string[] | undefined): string[] {
  const seen = new Set<string>()
  return (words ?? []).map((w) => w.trim()).filter((w) => w && !seen.has(w.toLowerCase()) && seen.add(w.toLowerCase()))
}
