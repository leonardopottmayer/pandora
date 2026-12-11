import type { Rect } from './geometry'
import { layoutOf, rootOf } from './tree'
import { newId, type BoardItem, type RawItem } from './model'
import { itemType, savedItem, textItem } from './registry'
import type { ItemStore } from './store'
import { plainText } from './text'

/** The clipboard type the board's items travel under; plain text goes beside it. */
export const CLIPBOARD_TYPE = 'application/x-pandora-whiteboard'

interface Copied {
  pandoraWhiteboard: 1
  items: RawItem[]
}

/**
 * What copying these items takes: them, what frames and groups among them hold, tree nodes' branches (a node whose
 * parent stays behind roots its copy, in its tree's layout), and the connectors attached to them; a
 * connector with an end on an item left behind keeps that end as a free point where it was. Items come as saved, with
 * links to items left behind dropped.
 */
export function copyOf(ids: string[], store: ItemStore): RawItem[] {
  const framed = [...ids, ...store.descendants(ids).map((item) => item.id)]
  const held = [...new Set([...framed, ...framed.flatMap((id) => store.branch(id).map((item) => item.id))])]
  const taken = new Set([...held, ...store.attachedTo(new Set(held)).map((item) => item.id)])
  return [...taken]
    .map((id) => store.get(id)!)
    .filter(Boolean)
    .sort((a, b) => a.z - b.z)
    .map((item) => {
      const copy: BoardItem = { ...item, ...itemType(item.type).relink?.(item, (old) => (taken.has(old) ? old : null)) }
      if (copy.parent && !taken.has(copy.parent)) delete copy.parent
      if (copy.tree?.parent && !taken.has(copy.tree.parent))
        copy.tree = { ...copy.tree, parent: undefined, layout: layoutOf(rootOf(item, (key) => store.get(key))) }
      return savedItem(copy)
    })
}

/** New items from copied ones: new ids (links between them follow), moved by (dx, dy), on top of `z` in their order. */
export function pasted(items: RawItem[], dx: number, dy: number, z: number): BoardItem[] {
  const ids = new Map(items.map((item) => [String(item.id), newId()]))
  const id = (old: string) => ids.get(old) ?? null
  return items.map((raw, i) => {
    const item = { x: 0, y: 0, w: 0, h: 0, rotation: 0, data: {}, ...raw } as BoardItem
    const definition = itemType(item.type)
    const copy: BoardItem = { ...item, id: ids.get(item.id)!, z: z + i + 1, ...definition.relink?.(item, id) }
    if (item.parent && ids.has(item.parent)) copy.parent = ids.get(item.parent)
    else delete copy.parent
    if (item.tree?.parent) copy.tree = { ...item.tree, parent: ids.get(item.tree.parent) }
    return { ...copy, ...(definition.translate ? definition.translate(copy, dx, dy) : { x: copy.x + dx, y: copy.y + dy }) }
  })
}

/** The box around the items that have one of their own, in board units. */
export const boxOf = (items: RawItem[]): Rect | null => {
  const boxed = items.filter((item) => !itemType(String(item.type)).place) as unknown as Rect[]
  if (!boxed.length) return null
  const x = Math.min(...boxed.map((r) => r.x))
  const y = Math.min(...boxed.map((r) => r.y))
  return { x, y, w: Math.max(...boxed.map((r) => r.x + r.w)) - x, h: Math.max(...boxed.map((r) => r.y + r.h)) - y }
}

export const serialize = (items: RawItem[]): string => JSON.stringify({ pandoraWhiteboard: 1, items } satisfies Copied)

/** Copied items read back, or null when the text is not ours. */
export function deserialize(text: string | null | undefined): RawItem[] | null {
  if (!text) return null
  try {
    const value = JSON.parse(text) as Partial<Copied>
    if (value?.pandoraWhiteboard !== 1 || !Array.isArray(value.items)) return null
    return value.items.filter((item) => !!item && typeof item.id === 'string' && typeof item.type === 'string')
  } catch {
    return null
  }
}

/** The items' text, for pasting elsewhere: frames' titles and each item's text, a blank line apart. */
export function textOf(items: RawItem[]): string {
  return items
    .map((raw) => {
      const item = { data: {}, ...raw } as BoardItem
      return typeof item.data.title === 'string' ? item.data.title : plainText(textItem(item).data.text)
    })
    .filter((text) => text.trim())
    .join('\n\n')
}
