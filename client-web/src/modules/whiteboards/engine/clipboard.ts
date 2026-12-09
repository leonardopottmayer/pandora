import { newId, plainText, savedItem, type BoardItem } from './model'
import { itemType, parentOf, textKeyOf } from './registry'
import type { ItemStore } from './store'
import { layoutOf, rootOf, treeParentOf } from './tree'

/** The clipboard type the board's items travel under (spec Q4 D5); plain text goes beside it. */
export const CLIPBOARD_TYPE = 'application/x-pandora-whiteboard'

interface Copied {
  pandoraWhiteboard: 1
  items: BoardItem[]
}

/**
 * What copying these items takes (spec Q4): them, what frames and groups among them hold, and the connectors attached
 * to them; a connector with an end on an item left behind keeps that end as a free point where it was. Items come as
 * saved (no computed boxes), with links to items left behind dropped.
 */
export function copyOf(ids: string[], store: ItemStore): BoardItem[] {
  const held = [...ids, ...store.descendants(ids)]
  // A tree node comes with its subtree (W3).
  const taken = new Set([...held, ...store.subtree(held)])
  for (const id of store.hangingOn(taken)) taken.add(id)
  return [...taken]
    .map((id) => store.get(id)!)
    .filter(Boolean)
    .sort((a, b) => a.z - b.z)
    .map((item) => {
      const definition = itemType(item.type)
      const copy: BoardItem = { ...item, ...definition.relink?.(item, (old) => (taken.has(old) ? old : null)) }
      const parent = parentOf(copy)
      if (parent && !taken.has(parent)) delete copy.parent
      // A node copied without its parent node is the root of its own tree, with its old tree's layout.
      const up = treeParentOf(copy)
      if (up && !taken.has(up)) {
        delete copy.treeParent
        copy.treeLayout = layoutOf(rootOf(item, (id) => store.get(id)))
      }
      return savedItem(copy)
    })
}

/**
 * New items from copied ones: new ids (links between them follow), moved by (dx, dy), on top of `z` in their order.
 * The store places connectors and groups when they are set.
 */
export function pasted(items: BoardItem[], dx: number, dy: number, z: number): BoardItem[] {
  const ids = new Map(items.map((item) => [item.id, newId()]))
  const id = (old: string) => ids.get(old) ?? null
  return items.map((item, i) => {
    const definition = itemType(item.type)
    const copy: BoardItem = { ...item, id: ids.get(item.id)!, z: z + i + 1, ...definition.relink?.(item, id) }
    const parent = parentOf(item)
    if (parent) {
      if (ids.has(parent)) copy.parent = ids.get(parent)
      else delete copy.parent
    }
    const up = treeParentOf(item)
    if (up) {
      if (ids.has(up)) copy.treeParent = ids.get(up)
      else delete copy.treeParent
    }
    if (definition.translate) Object.assign(copy, definition.translate(copy, dx, dy))
    else if (typeof item.x === 'number' && typeof item.y === 'number') Object.assign(copy, { x: item.x + dx, y: item.y + dy })
    return copy
  })
}

export const serialize = (items: BoardItem[]): string => JSON.stringify({ pandoraWhiteboard: 1, items } satisfies Copied)

/** Copied items read back, or null when the text is not ours. */
export function deserialize(text: string | null | undefined): BoardItem[] | null {
  if (!text) return null
  try {
    const value = JSON.parse(text) as Partial<Copied>
    if (value?.pandoraWhiteboard !== 1 || !Array.isArray(value.items)) return null
    return value.items.filter((item): item is BoardItem => !!item && typeof item.id === 'string' && typeof item.type === 'string')
  } catch {
    return null
  }
}

/** The items' text, for pasting elsewhere: frames' titles and each item's text, a blank line apart. */
export function textOf(items: BoardItem[]): string {
  return items
    .map((item) => (typeof item.title === 'string' ? item.title : plainText(item[textKeyOf(item)])))
    .filter((text) => text.trim())
    .join('\n\n')
}
