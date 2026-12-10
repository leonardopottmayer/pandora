export const whiteboardKeys = {
  all: ['whiteboards'] as const,
  boardList: (archived: boolean) => [...whiteboardKeys.all, 'list', archived] as const,
  board: (id: string) => [...whiteboardKeys.all, 'board', id] as const,
  templates: () => [...whiteboardKeys.all, 'templates'] as const,
  picture: (id: string, at: string | null) => [...whiteboardKeys.all, 'picture', id, at] as const,
  versions: (id: string) => [...whiteboardKeys.all, 'versions', id] as const,
}
