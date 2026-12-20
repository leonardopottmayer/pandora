import type { FeedItemDto, SourceFilters } from '../models'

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

/** Known news feeds for the follow dialog (§3.2): presets over the `rss` plugin. Checked by hand in Dec 2026. */
export const NEWS_PRESETS: { name: string; url: string }[] = [
  { name: 'BBC News', url: 'https://feeds.bbci.co.uk/news/rss.xml' },
  { name: 'BBC Technology', url: 'https://feeds.bbci.co.uk/news/technology/rss.xml' },
  { name: 'BBC News Brasil', url: 'https://feeds.bbci.co.uk/portuguese/rss.xml' },
  { name: 'CNN', url: 'http://rss.cnn.com/rss/edition.rss' },
  { name: 'G1', url: 'https://g1.globo.com/rss/g1/' },
  { name: 'G1 Tecnologia', url: 'https://g1.globo.com/rss/g1/tecnologia/' },
  { name: 'Folha (em cima da hora)', url: 'https://feeds.folha.uol.com.br/emcimadahora/rss091.xml' },
  { name: 'The Guardian (World)', url: 'https://www.theguardian.com/world/rss' },
  { name: 'The New York Times', url: 'https://rss.nytimes.com/services/xml/rss/nyt/HomePage.xml' },
  { name: 'The Verge', url: 'https://www.theverge.com/rss/index.xml' },
  { name: 'Ars Technica', url: 'https://feeds.arstechnica.com/arstechnica/index' },
  { name: 'Tecnoblog', url: 'https://tecnoblog.net/feed/' },
]

/** §4.4: one card per story, led by its first item in feed order; the story's other items ride along. */
export function groupStories(items: FeedItemDto[]): { item: FeedItemDto; others: FeedItemDto[] }[] {
  const groups: { item: FeedItemDto; others: FeedItemDto[] }[] = []
  const byStory = new Map<string, { item: FeedItemDto; others: FeedItemDto[] }>()
  for (const item of items) {
    const group = item.storyId ? byStory.get(item.storyId) : undefined
    if (group) group.others.push(item)
    else {
      const created = { item, others: [] }
      groups.push(created)
      if (item.storyId) byStory.set(item.storyId, created)
    }
  }
  return groups
}
