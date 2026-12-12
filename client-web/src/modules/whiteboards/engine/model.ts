import type { RichText } from './text'

/**
 * An item of the board (format version 1): the common fields on the item, its type's own in `data`. A connector has no
 * box of its own: the store places it, and the document leaves its box out.
 */
export interface BoardItem {
  id: string
  type: string
  x: number
  y: number
  w: number
  h: number
  rotation: number
  z: number
  parent?: string
  locked?: boolean
  /** Its place in a tree (a mind map): the parent node, and on the root the layout; `collapsed` hides its branch. */
  tree?: { parent?: string; layout?: string; collapsed?: boolean }
  /** A web or mail address, or `item:<id>` for another item of the board: a mark at its corner opens it. */
  link?: string
  /** One of `board.layers` by id; none is the base layer. */
  layer?: string
  data: ItemData
}

/** A type's own fields. Text items keep `text` and `style`; fields the engine does not know are saved untouched. */
export interface ItemData {
  text?: RichText
  style?: ItemStyle
  [field: string]: unknown
}

export interface ItemStyle {
  fill?: string
  fillOpacity?: number
  fontSize?: string
  font?: string
  align?: string
  valign?: string
  [field: string]: unknown
}

/** An item as the API has it: anything, until {@link parseDocument} looked at it. */
export type RawItem = Record<string, unknown>

export interface BoardDocument {
  version: 1
  board?: Record<string, unknown>
  items: RawItem[]
}

export const emptyDocument = (): BoardDocument => ({ version: 1, items: [] })

const isNumber = (value: unknown): value is number => typeof value === 'number' && Number.isFinite(value)

/**
 * The items the engine draws (with a box, or placed from others, as `placed` says) and the rest (a group, or malformed)
 * kept as they came, so a save never loses them.
 */
export function parseDocument(
  raw: unknown,
  placed: (type: string) => boolean = () => false,
): { board?: Record<string, unknown>; items: BoardItem[]; kept: RawItem[] } {
  const source = raw && typeof raw === 'object' ? (raw as Record<string, unknown>) : {}
  const items: BoardItem[] = []
  const kept: RawItem[] = []
  const seen = new Set<string>()
  for (const value of Array.isArray(source.items) ? source.items : []) {
    if (!value || typeof value !== 'object') continue
    const item = value as RawItem
    if (typeof item.id !== 'string' || !item.id || seen.has(item.id)) continue
    seen.add(item.id)
    const boxed = [item.x, item.y, item.rotation, item.z].every(isNumber) && isNumber(item.w) && isNumber(item.h) && item.w > 0 && item.h > 0
    const data = item.data && typeof item.data === 'object' ? { ...(item.data as object) } : {}
    if (typeof item.type === 'string' && boxed) items.push({ ...item, data } as BoardItem)
    else if (typeof item.type === 'string' && placed(item.type) && isNumber(item.z)) items.push({ ...item, x: 0, y: 0, w: 0, h: 0, rotation: 0, data } as BoardItem)
    else kept.push(item)
  }
  const board = source.board && typeof source.board === 'object' ? (source.board as Record<string, unknown>) : undefined
  return { board, items, kept }
}

/** Ids like the backend's: 12 letters and digits. */
export function newId(): string {
  const bytes = crypto.getRandomValues(new Uint8Array(12))
  return [...bytes].map((b) => 'abcdefghijklmnopqrstuvwxyz0123456789'[b % 36]).join('')
}

export const isLocked = (item: BoardItem): boolean => item.locked === true
