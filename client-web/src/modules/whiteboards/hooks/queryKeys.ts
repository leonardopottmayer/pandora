export const whiteboardKeys = {
  all: ['whiteboards'] as const,
  boards: () => [...whiteboardKeys.all, 'boards'] as const,
  boardList: (archived: boolean) => [...whiteboardKeys.boards(), 'list', archived] as const,
  board: (id: string) => [...whiteboardKeys.boards(), 'detail', id] as const,
  versions: (id: string) => [...whiteboardKeys.board(id), 'versions'] as const,
  folders: () => [...whiteboardKeys.all, 'folders'] as const,
  templates: () => [...whiteboardKeys.all, 'templates'] as const,
  packTemplates: () => [...whiteboardKeys.all, 'templates', 'packs'] as const,
  packs: () => [...whiteboardKeys.all, 'packs'] as const,
  packItems: (id: string, revision: number) => [...whiteboardKeys.packs(), id, revision] as const,
}
