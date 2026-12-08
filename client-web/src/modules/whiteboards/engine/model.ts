/** One run of text; marks (bold, links…) come in Q2 and are kept as they are until then. */
export interface TextRun {
  text: string
  marks?: unknown[]
}

export interface Paragraph {
  type: 'paragraph'
  content: TextRun[]
}

/** Rich text in Notes' run format (spec §3): a list of paragraphs. */
export type RichText = Paragraph[]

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

export const emptyDocument = (): BoardDocument => ({ version: 1, items: [] })

const isNumber = (value: unknown): value is number => typeof value === 'number' && Number.isFinite(value)

/** A document from the API (or anywhere): items missing a common field are dropped, everything else is kept. */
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

/** The text of rich text, paragraphs joined with line breaks, marks dropped. */
export function plainText(text: unknown): string {
  if (!Array.isArray(text)) return ''
  return text
    .map((p) => (Array.isArray(p?.content) ? p.content.map((r: TextRun) => r?.text ?? '').join('') : ''))
    .join('\n')
}

export const newId = (): string => crypto.randomUUID()
