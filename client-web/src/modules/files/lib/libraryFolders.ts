import type { LibraryFolder } from '../models'

const ROOT = '__root__'

/** Where the grid looks: every file, the root's, the ones nothing uses, or one folder's (by id). */
export type LibraryPlace = 'all' | 'root' | 'unused' | string

export const isFolderPlace = (place: LibraryPlace) => place !== 'all' && place !== 'root' && place !== 'unused'

export interface LibraryFolderNode extends LibraryFolder {
  children: LibraryFolderNode[]
}

/** Nests the flat folder list by parent, siblings by name. A folder whose parent is missing becomes a root. */
export function buildFolderTree(folders: LibraryFolder[]): LibraryFolderNode[] {
  const nodes = new Map(folders.map((f) => [f.id, { ...f, children: [] as LibraryFolderNode[] }]))
  const roots: LibraryFolderNode[] = []
  for (const node of nodes.values()) {
    const parent = node.parentId ? nodes.get(node.parentId) : undefined
    ;(parent ? parent.children : roots).push(node)
  }
  const sort = (list: LibraryFolderNode[]) => {
    list.sort((a, b) => a.name.localeCompare(b.name))
    list.forEach((n) => sort(n.children))
  }
  sort(roots)
  return roots
}

/** The folder and every folder under it — where a folder cannot be moved to. */
export function folderAndDescendants(folders: LibraryFolder[], id: string): Set<string> {
  const found = new Set([id])
  for (let grew = true; grew; ) {
    grew = false
    for (const f of folders)
      if (f.parentId && found.has(f.parentId) && !found.has(f.id)) {
        found.add(f.id)
        grew = true
      }
  }
  return found
}

/** The folder tree as TreeSelect options, the root first; `disabled` greys out folders that cannot be picked. */
export function folderOptions(folders: LibraryFolder[], rootLabel: string, disabled: Set<string> = new Set()) {
  type Option = { value: string; title: string; disabled?: boolean; children?: Option[] }
  const toOptions = (nodes: LibraryFolderNode[]): Option[] =>
    nodes.map((n) => ({ value: n.id, title: n.name, disabled: disabled.has(n.id), children: toOptions(n.children) }))
  return [{ value: ROOT, title: rootLabel }, ...toOptions(buildFolderTree(folders))]
}

/** A TreeSelect value back to a folder id, the root being null. */
export const fromFolderOption = (value: string) => (value === ROOT ? null : value)
export const toFolderOption = (folderId: string | null) => folderId ?? ROOT
