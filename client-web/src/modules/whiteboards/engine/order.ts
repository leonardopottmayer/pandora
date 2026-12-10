import { plainText, type BoardItem, type RichText } from './model'
import { presentOrder } from './present'
import { itemType, parentOf } from './registry'
import type { ItemStore } from './store'

/** An item in reading order (W5 D4), what it holds under it; a connector sits under the item it starts from. */
export interface ListNode {
  item: BoardItem
  children: ListNode[]
}

const isConnector = (item: BoardItem) => !!itemType(item.type).ends
const isGroup = (item: BoardItem) => itemType(item.type).container === 'group'
/** Top to bottom, then left to right. */
const byPlace = (a: BoardItem, b: BoardItem) => a.y - b.y || a.x - b.x

/**
 * The board in reading order (W5 D4): frames in presenting order with what they hold, then the items outside frames,
 * each level top to bottom, then left to right; groups give way to their members; a connector under the item it starts
 * from (one with a free start at the end). `include` leaves items out (a hidden layer's).
 */
export function readingOrder(store: ItemStore, include: (item: BoardItem) => boolean = () => true): ListNode[] {
  const items = store.all().filter(include)
  const from = new Map<string, BoardItem[]>()
  const loose: BoardItem[] = []
  for (const item of items.filter(isConnector)) {
    const start = (item.from as { item?: string } | undefined)?.item
    if (start && store.has(start) && include(store.get(start)!)) from.set(start, [...(from.get(start) ?? []), item])
    else loose.push(item)
  }

  // A group's members stand in its place, at any depth.
  const members = (id: string): BoardItem[] =>
    store.membersOf(id).flatMap((m) => {
      const item = store.get(m)!
      if (!include(item) || isConnector(item)) return []
      return isGroup(item) ? members(item.id) : [item]
    })
  const node = (item: BoardItem): ListNode => {
    const held = itemType(item.type).container ? members(item.id) : []
    const lines = (from.get(item.id) ?? []).map((c) => ({ item: c, children: [] }))
    return { item, children: [...level(held), ...lines] }
  }
  const level = (list: BoardItem[]): ListNode[] => {
    const frames = presentOrder(list.filter((item) => itemType(item.type).container === 'frame'))
    const rest = list.filter((item) => itemType(item.type).container !== 'frame').sort(byPlace)
    return [...frames, ...rest].map(node)
  }

  const top = items.filter((item) => {
    if (isConnector(item)) return false
    const parent = store.get(parentOf(item) ?? '')
    return !parent || !include(parent)
  })
  return [...level(top.flatMap((item) => (isGroup(item) ? members(item.id) : [item]))), ...loose.map((item) => ({ item, children: [] }))]
}

/** The nodes in order, depth first. */
export function flatten(nodes: ListNode[]): BoardItem[] {
  return nodes.flatMap((n) => [n.item, ...flatten(n.children)])
}

/** Every text an item shows, as plain text: its text or label, title, lanes' titles and sections (W5 D1). */
export function textOf(item: BoardItem): string {
  const parts = [plainText(item.text), plainText(item.label)]
  if (typeof item.title === 'string') parts.push(item.title)
  if (Array.isArray(item.lanes)) for (const lane of item.lanes as { title?: unknown }[]) if (typeof lane?.title === 'string') parts.push(lane.title)
  if (item.sections && typeof item.sections === 'object') for (const text of Object.values(item.sections as Record<string, RichText>)) parts.push(plainText(text))
  // W6: a code block's code, a grid's cells, a flip card's back.
  if (typeof item.code === 'string') parts.push(item.code)
  if (Array.isArray(item.cells)) for (const row of item.cells) if (Array.isArray(row)) for (const cell of row) parts.push(plainText((cell as { text?: unknown } | null)?.text))
  parts.push(plainText(item.back))
  return parts.filter(Boolean).join('\n')
}

/** Case and accents left out, for find (D1). */
export const folded = (text: string): string => text.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase()

/** The items whose text holds the query, in reading order (D1); none for a blank query. */
export function findMatches(store: ItemStore, query: string, include: (item: BoardItem) => boolean): BoardItem[] {
  const q = folded(query.trim())
  if (!q) return []
  return flatten(readingOrder(store, include)).filter((item) => folded(textOf(item)).includes(q))
}
