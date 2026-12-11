import type { WorkItemSummaryDto } from '../models'

export type ItemNode = WorkItemSummaryDto & { children?: ItemNode[] }

/**
 * The flat item list as a tree by parent, roots and siblings by number. An item whose parent is not in
 * the list (filtered out) shows as a root, so nothing disappears.
 */
export function buildTree(items: WorkItemSummaryDto[]): ItemNode[] {
  const nodes = new Map(items.map((i) => [i.id, { ...i } as ItemNode]))
  const roots: ItemNode[] = []
  for (const node of [...nodes.values()].sort((a, b) => a.number - b.number)) {
    const parent = node.parentId ? nodes.get(node.parentId) : undefined
    if (parent) (parent.children ??= []).push(node)
    else roots.push(node)
  }
  return roots
}

/** The ids of the item and everything under it: what cannot be its parent. */
export function subtreeIds(items: WorkItemSummaryDto[], rootId: string): Set<string> {
  const ids = new Set([rootId])
  let grew = true
  while (grew) {
    grew = false
    for (const i of items)
      if (i.parentId && ids.has(i.parentId) && !ids.has(i.id)) {
        ids.add(i.id)
        grew = true
      }
  }
  return ids
}
