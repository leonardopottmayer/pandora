import { isList, type RichText, type TextBlock, type TextMark } from './text'

export type Measure = (text: string, font: string) => number

export const FONT_SIZES: Record<string, number> = { s: 14, m: 18, l: 28, xl: 40 }
/** `auto` (W1 D3): the largest size from `m` down to this one that fits the box. */
export const AUTO_MIN_SIZE = 10
/** The font families besides the board's own (`sans`), W1 D6; `hand` is self-hosted by the web. */
export const FONT_FAMILIES: Record<string, string> = {
  serif: 'Georgia, "Times New Roman", serif',
  mono: 'ui-monospace, SFMono-Regular, Consolas, monospace',
  hand: '"Caveat", "Segoe Print", "Comic Sans MS", cursive',
}
export const LINE_HEIGHT = 1.3
/** A list level's indent, in ems; the marker sits in it, right-aligned before the text. */
export const LIST_INDENT = 1.5
export const MARKER_GAP = 0.4
export const MONOSPACE = 'ui-monospace, SFMono-Regular, Consolas, monospace'
const ELLIPSIS = '…'

export type Align = 'left' | 'center' | 'right'

export const fontSizeOf = (style: unknown): number =>
  FONT_SIZES[(style as { fontSize?: string } | undefined)?.fontSize ?? 'm'] ?? FONT_SIZES.m

/** Whether the text shrinks to fit its box (W1 D3). */
export const isAutoSize = (style: unknown): boolean => (style as { fontSize?: string } | undefined)?.fontSize === 'auto'

/** The item's font family: one of {@link FONT_FAMILIES}, else the board's. */
export const familyOf = (style: unknown, board: string): string =>
  FONT_FAMILIES[(style as { font?: string } | undefined)?.font ?? ''] ?? board

export type VAlign = 'top' | 'middle' | 'bottom'

export const valignOf = (style: unknown): VAlign => {
  const valign = (style as { valign?: string } | undefined)?.valign
  return valign === 'top' || valign === 'bottom' ? valign : 'middle'
}

export const alignOf = (style: unknown): Align => {
  const align = (style as { align?: string } | undefined)?.align
  return align === 'left' || align === 'right' ? align : 'center'
}

export const fontOf = (size: number, family: string): string => `${size}px ${family}`

const has = (marks: TextMark[] | undefined, type: string) => !!marks?.some((m) => m.type === type)

/** The CSS font of a run: bold and italic from its marks, code in a monospace font. */
export function runFont(marks: TextMark[] | undefined, size: number, family: string): string {
  return `${has(marks, 'italic') ? 'italic ' : ''}${has(marks, 'bold') ? 'bold ' : ''}${size}px ${has(marks, 'code') ? MONOSPACE : family}`
}

/** A piece of a line drawn in one font with one set of marks; `x` from the text box's left edge. */
export interface Segment {
  text: string
  x: number
  width: number
  font: string
  marks: TextMark[]
}

export interface Line {
  segments: Segment[]
  /** A list item's bullet or number, or a to-do's box, on its first line only. */
  marker?: { text: string; x: number; font: string }
  /** Its height when not the text size's (a heading's line); see {@link lineHeightOf}. */
  height?: number
  /** A quote's line: where its bar runs, from the text box's left edge. */
  bar?: number
  /** A divider: a rule across the box, no text. */
  rule?: boolean
  /** A to-do's first line: which to-do it is, counting every to-do of the text in order (nested ones included). */
  todo?: number
}

/** A line's height at the text's size. */
export const lineHeightOf = (line: Line, size: number): number => line.height ?? size * LINE_HEIGHT

/** The height of laid-out lines at the text's size. */
export const linesHeight = (lines: Line[], size: number): number => lines.reduce((h, line) => h + lineHeightOf(line, size), 0)

/** A heading's size against the text's, by level (Notes' `heading` block, `props.level` 1–3). */
export const HEADING_SCALE: Record<number, number> = { 1: 1.6, 2: 1.35, 3: 1.15 }
const levelOf = (block: TextBlock): number => {
  const level = (block.props as { level?: unknown } | undefined)?.level
  return level === 2 || level === 3 ? level : 1
}
const isChecked = (block: TextBlock): boolean => (block.props as { checked?: unknown } | undefined)?.checked === true
/** Adds a mark to every run (a heading's bold, a done to-do's strike). */
const marked = (block: TextBlock, type: string): TextBlock => ({
  ...block,
  content: (block.content ?? []).map((run) => (run.marks?.some((m) => m.type === type) ? run : { ...run, marks: [...(run.marks ?? []), { type }] })),
})

export interface LayoutOptions {
  width: number
  height: number
  size: number
  family: string
  align: Align
}

const BULLETS = ['•', '◦', '▪']

function numberLabel(n: number, depth: number): string {
  if (depth % 3 === 1) return `${String.fromCharCode(96 + (((n - 1) % 26) + 1))}.`
  if (depth % 3 === 2) return `${roman(n)}.`
  return `${n}.`
}

function roman(n: number): string {
  const table: [number, string][] = [[10, 'x'], [9, 'ix'], [5, 'v'], [4, 'iv'], [1, 'i']]
  let out = ''
  for (const [value, letters] of table) {
    while (n >= value) {
      out += letters
      n -= value
    }
  }
  return out
}

interface Piece {
  text: string
  font: string
  marks: TextMark[]
  width: number
  space: boolean
}

/**
 * Lays out rich text in a box: words wrap across runs of different fonts, a word wider than the line breaks by
 * letters, lists indent by level with their marker in the indent, paragraphs follow `align` (lists stay left, as in
 * the HTML editor). Lines past the box's height are cut and the last one ends with `…`. The editor uses the same
 * sizes (LINE_HEIGHT, LIST_INDENT, MARKER_GAP), so nothing jumps between editing and drawing.
 */
export function layoutText(text: RichText, o: LayoutOptions, measure: Measure): Line[] {
  const lines: Line[] = []
  const indent = o.size * LIST_INDENT
  let todos = 0
  const walk = (blocks: TextBlock[], depth: number) => {
    let number = 0
    for (const block of blocks) {
      number = block.type === 'numbered' ? number + 1 : 0
      const first = lines.length
      if (block.type === 'divider') {
        lines.push({ segments: [], rule: true })
        continue
      }
      if (block.type === 'heading') {
        const size = o.size * HEADING_SCALE[levelOf(block)]
        layoutBlock(marked(block, 'bold'), depth * indent, o.align, { ...o, size }, measure, lines)
        for (let i = first; i < lines.length; i++) lines[i].height = size * LINE_HEIGHT
        continue
      }
      if (block.type === 'quote') {
        layoutBlock(block, depth * indent + o.size, 'left', o, measure, lines)
        for (let i = first; i < lines.length; i++) lines[i].bar = depth * indent + o.size * 0.3
        continue
      }
      const todo = block.type === 'todo'
      const list = isList(block) || todo
      const left = list ? (depth + 1) * indent : depth * indent
      const marker = todo ? (isChecked(block) ? '☑' : '☐') : list ? (block.type === 'numbered' ? numberLabel(number, depth) : BULLETS[depth % 3]) : null
      layoutBlock(todo && isChecked(block) ? marked(block, 'strike') : block, left, list ? 'left' : o.align, o, measure, lines)
      if (marker) {
        const font = runFont(undefined, o.size, o.family)
        lines[first].marker = { text: marker, x: left - o.size * MARKER_GAP - measure(marker, font), font }
      }
      if (todo) lines[first].todo = todos++
      if (Array.isArray(block.children)) walk(block.children, depth + 1)
    }
  }
  walk(text, 0)
  return cut(lines, o, measure)
}

function layoutBlock(block: TextBlock, left: number, align: Align, o: LayoutOptions, measure: Measure, lines: Line[]) {
  const available = Math.max(1, o.width - left)
  const pieces: Piece[] = []
  for (const run of Array.isArray(block.content) ? block.content : []) {
    const font = runFont(run.marks, o.size, o.family)
    const marks = run.marks ?? []
    for (const token of (run.text ?? '').split(/(\s+)/)) {
      if (token) pieces.push({ text: token, font, marks, width: measure(token, font), space: /^\s+$/.test(token) })
    }
  }

  let line: Piece[] = []
  let used = 0
  const flush = () => {
    lines.push(place(line, left, available, align))
    line = []
    used = 0
  }
  for (let piece of pieces) {
    if (line.length && used + piece.width > available && !piece.space) flush()
    // A wrapped line does not start with the space it wrapped at.
    if (!line.length && piece.space && piece !== pieces[0]) continue
    // A word wider than the line: cut it where it overflows.
    while (piece.width > available - used && piece.text.length > 1 && !piece.space) {
      let cut = piece.text.length - 1
      while (cut > 1 && measure(piece.text.slice(0, cut), piece.font) > available - used) cut--
      const head = piece.text.slice(0, cut)
      line.push({ ...piece, text: head, width: measure(head, piece.font) })
      flush()
      const rest = piece.text.slice(cut)
      piece = { ...piece, text: rest, width: measure(rest, piece.font) }
    }
    line.push(piece)
    used += piece.width
  }
  flush()
}

/** Joins a line's pieces into segments and places them by alignment; trailing spaces do not count. */
function place(pieces: Piece[], left: number, available: number, align: Align): Line {
  let end = pieces.length
  while (end > 0 && pieces[end - 1].space) end--
  const content = pieces.slice(0, end).reduce((w, p) => w + p.width, 0)
  let x = left + (align === 'center' ? (available - content) / 2 : align === 'right' ? available - content : 0)
  const segments: Segment[] = []
  for (const p of pieces.slice(0, end)) {
    const last = segments[segments.length - 1]
    if (last && last.font === p.font && last.marks === p.marks) {
      last.text += p.text
      last.width += p.width
    } else {
      segments.push({ text: p.text, x, width: p.width, font: p.font, marks: p.marks })
    }
    x += p.width
  }
  return { segments }
}

/** Keeps the lines that fit the height; the last kept line ends with `…` when some were dropped. */
function cut(lines: Line[], o: LayoutOptions, measure: Measure): Line[] {
  let fit = 0
  for (let used = 0; fit < lines.length && used + lineHeightOf(lines[fit], o.size) <= o.height + 0.01; fit++) used += lineHeightOf(lines[fit], o.size)
  fit = Math.max(1, fit)
  if (lines.length <= fit) return lines
  const kept = lines.slice(0, fit)
  const last = { ...kept[fit - 1], segments: kept[fit - 1].segments.map((s) => ({ ...s })) }
  const tail = last.segments[last.segments.length - 1]
  const font = tail?.font ?? runFont(undefined, o.size, o.family)
  const room = o.width - measure(ELLIPSIS, font)
  while (last.segments.length) {
    const s = last.segments[last.segments.length - 1]
    if (s.x + s.width <= room) break
    s.text = s.text.slice(0, -1).trimEnd()
    s.width = measure(s.text, s.font)
    if (!s.text) last.segments.pop()
  }
  const end = last.segments.length ? last.segments[last.segments.length - 1] : null
  last.segments.push({ text: ELLIPSIS, x: end ? end.x + end.width : 0, width: measure(ELLIPSIS, font), font, marks: [] })
  kept[fit - 1] = last
  return kept
}

/**
 * The text at the largest size from `o.size` down to {@link AUTO_MIN_SIZE} whose lines all fit the box's height; at the
 * smallest, cut like any text (W1 D3).
 */
export function fitText(text: RichText, o: LayoutOptions, measure: Measure): { lines: Line[]; size: number } {
  for (let size = o.size; size > AUTO_MIN_SIZE; size--) {
    const lines = layoutText(text, { ...o, size, height: Infinity }, measure)
    if (linesHeight(lines, size) <= o.height) return { lines, size }
  }
  return { lines: layoutText(text, { ...o, size: AUTO_MIN_SIZE }, measure), size: AUTO_MIN_SIZE }
}

/** Lines per text value: the text array is replaced on every edit, so it is the cache key with the box and style. */
export class TextLayoutCache {
  private cache = new WeakMap<object, { key: string; lines: Line[]; size: number }>()

  lines(text: RichText, o: LayoutOptions, measure: Measure): Line[] {
    return this.laid(text, o, measure, false).lines
  }

  /** The lines at the size that fits (`o.size` the largest), and that size. */
  fitted(text: RichText, o: LayoutOptions, measure: Measure): { lines: Line[]; size: number } {
    return this.laid(text, o, measure, true)
  }

  /** Forgets every layout: a font loaded, so widths changed. */
  clear(): void {
    this.cache = new WeakMap()
  }

  private laid(text: RichText, o: LayoutOptions, measure: Measure, fit: boolean) {
    const key = `${o.width}|${o.height}|${o.size}|${o.family}|${o.align}|${fit}`
    const hit = this.cache.get(text)
    if (hit?.key === key) return hit
    const laid = fit ? fitText(text, o, measure) : { lines: layoutText(text, o, measure), size: o.size }
    this.cache.set(text, { key, ...laid })
    return laid
  }
}
