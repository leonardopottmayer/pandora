import type { FolderDto } from '../models'

/** The drag type a list row carries (`board:<id>` or `folder:<id>`), so a folder row or the path takes it. */
export const ROW_DRAG = 'application/x-pandora-board-row'

/** The folders from the root down to `id`, for the path on top. */
export function folderPath(folders: FolderDto[], id: string | null): FolderDto[] {
  const byId = new Map(folders.map((f) => [f.id, f]))
  const path: FolderDto[] = []
  for (let at = id ? byId.get(id) : undefined; at && path.length < 100; at = at.parentId ? byId.get(at.parentId) : undefined) path.unshift(at)
  return path
}
