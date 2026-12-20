import type { FeedQuery } from '../models'

export const radarKeys = {
  all: ['radar'] as const,
  plugins: () => [...radarKeys.all, 'plugins'] as const,
  radars: () => [...radarKeys.all, 'radars'] as const,
  sources: (radarId?: string) => [...radarKeys.all, 'sources', radarId ?? 'all'] as const,
  topics: (radarId?: string) => [...radarKeys.all, 'topics', radarId ?? 'all'] as const,
  items: () => [...radarKeys.all, 'items'] as const,
  itemList: (query: FeedQuery) => [...radarKeys.items(), query] as const,
}
