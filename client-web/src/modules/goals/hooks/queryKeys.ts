export const goalKeys = {
  all: ['goals'] as const,
  goals: () => [...goalKeys.all, 'goals'] as const,
  goalList: (archived: boolean) => [...goalKeys.goals(), 'list', archived] as const,
  sources: () => [...goalKeys.all, 'sources'] as const,
  entries: () => [...goalKeys.all, 'entries'] as const,
  entryList: (params: { from: string; to: string; goalId?: string }) => [...goalKeys.entries(), 'list', params] as const,
}
