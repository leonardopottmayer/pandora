import { isPlaced } from './registry'

/** A mark on a run, as in Notes: `bold`, `italic`, `underline`, `strike`, `code`, `link` (`attrs.href`), `color` and
 * `highlight` (`attrs.color`). Marks the board does not know are kept and not drawn. */
export interface TextMark {
  type: string
  attrs?: Record<string, unknown>
}

export interface TextRun {
  text: string
  marks?: TextMark[]
}

/** A block of an item's text: `paragraph`, `bulleted` or `numbered` (sub-items in `children`), Notes' format (spec §3). */
export interface TextBlock {
  type: string
  id?: string
  content?: TextRun[]
  children?: TextBlock[]
  [field: string]: unknown
}

/** Rich text: a subset of Notes' blocks. Unknown block types are drawn as paragraphs. */
export type RichText = TextBlock[]

export const isList = (block: TextBlock): boolean => block.type === 'bulleted' || block.type === 'numbered'

/** The fields every item has (spec §4); everything else belongs to its type and is kept untouched. */
export interface BoardItem {
  id: string
  type: string
  x: number
  y: number
  w: number
  h: number
  rotation: number
  z: number
  [field: string]: unknown
}

export interface BoardDocument {
  version: 1
  items: BoardItem[]
  [field: string]: unknown
}

export const FORMAT_VERSION = 1

/** The board's own settings (W1 D4), the document's `board`: its background and the area it opens on. */
export interface BoardSettings {
  background?: string
  view?: { x: number; y: number; w: number; h: number }
  /** Connectors jump over the ones below where they cross (W2 D4). */
  lineJumps?: boolean
  /** Named sets of items that hide and lock together (W5 D3), in panel order; the base layer is `base`. */
  layers?: BoardLayer[]
}

/** A board layer (W5 D3): items name it in `layer`; `base` holds the rest and has no name. */
export interface BoardLayer {
  id: string
  name?: string
  hidden?: boolean
  locked?: boolean
}

export const BASE_LAYER = 'base'

/** Where an item links (W5 D2): another item of the board (`item:{id}`), a safe URL, or nothing. */
export function linkOf(item: BoardItem): { item: string } | { url: string } | null {
  const link = item.link
  if (typeof link !== 'string') return null
  if (link.startsWith('item:')) return link.length > 5 ? { item: link.slice(5) } : null
  return /^(https?:\/\/|mailto:)/i.test(link) ? { url: link } : null
}

/** A locked item (W1 D2): selected, never moved, resized, edited, restyled or deleted until unlocked. */
export const isLocked = (item: BoardItem): boolean => item.locked === true

export const emptyDocument = (): BoardDocument => ({ version: 1, items: [] })

const isNumber = (value: unknown): value is number => typeof value === 'number' && Number.isFinite(value)

/** A document from the API (or anywhere): items missing a common field are dropped, everything else is kept. Needs the
 * built-in types registered (`registerBuiltins`), to know which types are placed by others. */
export function parseDocument(raw: unknown): BoardDocument {
  if (!raw || typeof raw !== 'object') return emptyDocument()
  const source = raw as Record<string, unknown>
  const items = Array.isArray(source.items) ? source.items : []
  const seen = new Set<string>()
  const valid: BoardItem[] = []
  for (const value of items) {
    if (!value || typeof value !== 'object') continue
    const item = value as Record<string, unknown>
    if (typeof item.id !== 'string' || !item.id || seen.has(item.id) || typeof item.type !== 'string') continue
    // A connector has no place of its own: the store computes it (spec Q3).
    if (isPlaced(item.type)) {
      if (!isNumber(item.z)) continue
      seen.add(item.id)
      valid.push({ ...item, x: 0, y: 0, w: 1, h: 1, rotation: 0 } as BoardItem)
      continue
    }
    if (![item.x, item.y, item.rotation, item.z].every(isNumber)) continue
    if (!isNumber(item.w) || !isNumber(item.h) || item.w <= 0 || item.h <= 0) continue
    seen.add(item.id)
    valid.push({ ...item } as BoardItem)
  }
  return { ...source, version: FORMAT_VERSION, items: valid }
}

/** Plain text as rich text: one paragraph per line, runs without marks. */
export function richText(plain: string): RichText {
  if (!plain) return []
  return plain.split(/\r?\n/).map((line) => ({ type: 'paragraph', content: line ? [{ text: line }] : [] }))
}

/** The text without marks, lists as `- ` and `1. ` with two spaces per level (the backend's plain text). */
export function plainText(text: unknown): string {
  const lines: string[] = []
  const walk = (blocks: unknown, depth: number) => {
    if (!Array.isArray(blocks)) return
    let number = 0
    for (const block of blocks as TextBlock[]) {
      number = block?.type === 'numbered' ? number + 1 : 0
      const marker = block?.type === 'numbered' ? `${number}. ` : block?.type === 'bulleted' ? '- ' : ''
      const runs = Array.isArray(block?.content) ? block.content : []
      lines.push(`${marker ? '  '.repeat(depth) : ''}${marker}${runs.map((r) => r?.text ?? '').join('')}`)
      walk(block?.children, depth + 1)
    }
  }
  walk(text, 0)
  return lines.join('\n')
}

export const newId = (): string => crypto.randomUUID()

/** An item as saved: a placed item (a connector, a group) without the box the store computed for it (spec Q3 D1). */
export function savedItem(item: BoardItem): BoardItem {
  if (!isPlaced(item.type)) return item
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  const { x, y, w, h, rotation, ...rest } = item
  return rest as BoardItem
}
