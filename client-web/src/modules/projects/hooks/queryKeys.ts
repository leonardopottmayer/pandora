export const projectKeys = {
  all: ['projects'] as const,
  list: (archived: boolean) => [...projectKeys.all, 'list', archived] as const,
  detail: (key: string) => [...projectKeys.all, 'detail', key] as const,
  items: (projectKey: string) => [...projectKeys.all, 'items', projectKey] as const,
  item: (key: string) => [...projectKeys.all, 'item', key] as const,
  boards: (projectKey: string) => [...projectKeys.all, 'boards', projectKey] as const,
  board: (projectKey: string, id: string, iterationId?: string) => [...projectKeys.boards(projectKey), id, iterationId ?? null] as const,
  backlog: (projectKey: string, levelId: string, showCompleted: boolean) =>
    [...projectKeys.all, 'backlog', projectKey, levelId, showCompleted] as const,
  iterations: (projectKey: string) => [...projectKeys.all, 'iterations', projectKey] as const,
  sprint: (projectKey: string, id: string) => [...projectKeys.iterations(projectKey), 'sprint', id] as const,
  members: (projectKey: string) => [...projectKeys.all, 'members', projectKey] as const,
  areas: (projectKey: string) => [...projectKeys.all, 'areas', projectKey] as const,
  releases: (projectKey: string) => [...projectKeys.all, 'releases', projectKey] as const,
  savedQueries: (projectKey: string) => [...projectKeys.all, 'savedQueries', projectKey] as const,
}
