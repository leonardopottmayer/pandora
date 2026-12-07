export const projectKeys = {
  all: ['projects'] as const,
  list: (archived: boolean) => [...projectKeys.all, 'list', archived] as const,
  detail: (key: string) => [...projectKeys.all, 'detail', key] as const,
  items: (projectKey: string) => [...projectKeys.all, 'items', projectKey] as const,
  item: (key: string) => [...projectKeys.all, 'item', key] as const,
  boards: (projectKey: string) => [...projectKeys.all, 'boards', projectKey] as const,
  board: (projectKey: string, id: string) => [...projectKeys.boards(projectKey), id] as const,
}
