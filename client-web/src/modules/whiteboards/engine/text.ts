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

/** A block of an item's text: `paragraph`, `bulleted` or `numbered` (sub-items in `children`), Notes' format. */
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
