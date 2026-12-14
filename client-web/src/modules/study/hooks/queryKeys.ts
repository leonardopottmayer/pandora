export const studyKeys = {
  all: ['study'] as const,
  catalog: () => [...studyKeys.all, 'catalog'] as const,
  today: (topicId?: string) => [...studyKeys.all, 'today', topicId ?? 'all'] as const,
  topics: () => [...studyKeys.all, 'topics'] as const,
  sources: (topicId: string) => [...studyKeys.all, 'sources', topicId] as const,
  cards: (topicId: string) => [...studyKeys.all, 'cards', topicId] as const,
  cardSource: (cardId: string) => [...studyKeys.all, 'card-source', cardId] as const,
}
