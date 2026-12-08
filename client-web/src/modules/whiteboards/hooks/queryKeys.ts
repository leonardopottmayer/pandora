export const whiteboardKeys = {
  all: ['whiteboards'] as const,
  boardList: (archived: boolean) => [...whiteboardKeys.all, 'list', archived] as const,
  board: (id: string) => [...whiteboardKeys.all, 'board', id] as const,
}
