export const whiteboardKeys = {
  all: ['whiteboards'] as const,
  boards: () => [...whiteboardKeys.all, 'boards'] as const,
  boardList: (archived: boolean) => [...whiteboardKeys.boards(), 'list', archived] as const,
  board: (id: string) => [...whiteboardKeys.boards(), 'detail', id] as const,
  templates: () => [...whiteboardKeys.all, 'templates'] as const,
}
