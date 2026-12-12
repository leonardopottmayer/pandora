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

/**
 * A block of an item's text, Notes' format: `paragraph`, `bulleted`, `numbered` or `todo` (`props.checked`; sub-items in
 * `children`), and in a document `heading` (`props.level` 1–3), `quote` and `divider`.
 */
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

/** The text without marks, lists as `- `, `1. ` and `[ ] ` with two spaces per level, headings as `# `, quotes as `> ` and dividers as `---` (the backend's plain text). */
export function plainText(text: unknown): string {
  const lines: string[] = []
  const walk = (blocks: unknown, depth: number) => {
    if (!Array.isArray(blocks)) return
    let number = 0
    for (const block of blocks as TextBlock[]) {
      number = block?.type === 'numbered' ? number + 1 : 0
      const checked = (block?.props as { checked?: unknown } | undefined)?.checked === true
      const level = Number((block?.props as { level?: unknown } | undefined)?.level) || 1
      const marker = block?.type === 'numbered' ? `${number}. ` : block?.type === 'bulleted' ? '- ' : block?.type === 'todo' ? (checked ? '[x] ' : '[ ] ') : ''
      if (block?.type === 'divider') {
        lines.push('---')
        continue
      }
      const prefix = block?.type === 'heading' ? `${'#'.repeat(level)} ` : block?.type === 'quote' ? '> ' : ''
      const runs = Array.isArray(block?.content) ? block.content : []
      lines.push(`${marker ? '  '.repeat(depth) : ''}${marker}${prefix}${runs.map((r) => r?.text ?? '').join('')}`)
      walk(block?.children, depth + 1)
    }
  }
  walk(text, 0)
  return lines.join('\n')
}
