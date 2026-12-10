import type { Point, Rect } from '../../geometry'
import { plainText, richText, type BoardItem, type RichText } from '../../model'
import { registerItemType, type ItemTypeDefinition, type TextFit, type TextSlot } from '../../registry'
import { familyOf, fontSizeOf, LINE_HEIGHT } from '../../textLayout'
import { drawText, fillWith, inkOn, textLayout } from '../drawText'

/** A cell: rich text like a sticky's, and its own fill. */
export interface GridCell {
  text?: RichText
  fill?: string
}

export const TITLE_SLOT = 'title'
export const TITLE_HEIGHT = 40
export const CELL_PADDING = 8
export const MIN_COLUMN = 40
export const MAX_ROWS = 50
export const MAX_COLUMNS = 20
const MIN_SCREEN_SIZE = 4

export const cellKey = (row: number, column: number): string => `${row}:${column}`

/** A slot's row and column, or null for the title. */
export function cellOf(key: string): { row: number; column: number } | null {
  const m = /^(\d+):(\d+)$/.exec(key)
  return m ? { row: Number(m[1]), column: Number(m[2]) } : null
}

/** The rows of cells, each as wide as the columns (missing cells read as empty). */
export function cellsOf(item: BoardItem): GridCell[][] {
  const columns = columnsOf(item).length
  const rows = Array.isArray(item.cells) ? (item.cells as unknown[]) : []
  return rows.map((row) => {
    const cells = Array.isArray(row) ? (row as GridCell[]) : []
    return Array.from({ length: columns }, (_, c) => (cells[c] && typeof cells[c] === 'object' ? cells[c] : {}))
  })
}

/** The columns' widths, as proportions of the grid's width (W6: a resize keeps them). */
export function columnsOf(item: BoardItem): number[] {
  const columns = Array.isArray(item.columns) ? (item.columns as unknown[]).filter((c): c is number => typeof c === 'number' && c > 0) : []
  return columns.length ? columns : [1]
}

const titleOf = (item: BoardItem): string => (typeof item.title === 'string' ? item.title : '')
const hasHeader = (item: BoardItem): boolean => item.header === true

/** Where the column lines fall across the grid: `columns + 1` edges from 0 to its width. */
export function columnEdges(item: BoardItem): number[] {
  const columns = columnsOf(item)
  const total = columns.reduce((a, b) => a + b, 0)
  const edges = [0]
  for (const c of columns) edges.push(edges[edges.length - 1] + (item.w * c) / total)
  return edges
}

/** A cell's text box in its column, `top` to `top + h`. */
const textBox = (edges: number[], column: number, top: number, h: number): Rect => ({
  x: edges[column] + CELL_PADDING,
  y: top + CELL_PADDING,
  w: Math.max(1, edges[column + 1] - edges[column] - CELL_PADDING * 2),
  h: Math.max(1, h - CELL_PADDING * 2),
})

/** The smallest a row can be: one line of the grid's text. */
const minRow = (item: BoardItem): number => Math.ceil(fontSizeOf(item.style) * LINE_HEIGHT + CELL_PADDING * 2)

/**
 * Where the row lines fall down the grid: `rows + 1` edges from the bottom of the title. Each row is as tall as its
 * tallest cell's text; without what laying text out needs, the rows share the grid's height.
 */
export function rowEdges(item: BoardItem, fit?: TextFit): number[] {
  const cells = cellsOf(item)
  const edges = [TITLE_HEIGHT]
  if (!fit) {
    const h = Math.max(minRow(item), (item.h - TITLE_HEIGHT) / Math.max(1, cells.length))
    cells.forEach(() => edges.push(edges[edges.length - 1] + h))
    return edges
  }
  const columns = columnEdges(item)
  const size = fontSizeOf(item.style)
  for (const row of cells) {
    let tallest = minRow(item)
    row.forEach((cell, c) => {
      if (!Array.isArray(cell.text) || !cell.text.length) return
      const box = textBox(columns, c, 0, Infinity)
      const { lines } = textLayout(item, box, fit.layout, fit.measure, fit.family, cell.text)
      tallest = Math.max(tallest, Math.ceil(lines.length * size * LINE_HEIGHT + CELL_PADDING * 2))
    })
    edges.push(edges[edges.length - 1] + tallest)
  }
  return edges
}

/** The cell under a point of the grid's frame, if any. */
export function cellAt(item: BoardItem, p: Point, fit?: TextFit): { row: number; column: number } | null {
  if (p.x < 0 || p.x > item.w) return null
  const rows = rowEdges(item, fit)
  const columns = columnEdges(item)
  const row = rows.findIndex((y, i) => i < rows.length - 1 && p.y >= y && p.y <= rows[i + 1])
  const column = columns.findIndex((x, i) => i < columns.length - 1 && p.x >= x && p.x <= columns[i + 1])
  return row < 0 || column < 0 ? null : { row, column }
}

/** A cell's box in the grid's frame. */
export function cellRect(item: BoardItem, row: number, column: number, fit?: TextFit): Rect {
  const rows = rowEdges(item, fit)
  const columns = columnEdges(item)
  return { x: columns[column], y: rows[row], w: columns[column + 1] - columns[column], h: rows[row + 1] - rows[row] }
}

/** The grid with a row added before `at` (at the end when `at` is the row count). */
export function withRow(item: BoardItem, at: number): Partial<BoardItem> {
  const cells = cellsOf(item)
  if (cells.length >= MAX_ROWS) return {}
  const row = columnsOf(item).map(() => ({}))
  return { cells: [...cells.slice(0, at), row, ...cells.slice(at)] }
}

/** The grid with a column added before `at`, half as wide as the one it splits from. */
export function withColumn(item: BoardItem, at: number): Partial<BoardItem> {
  const columns = columnsOf(item)
  if (columns.length >= MAX_COLUMNS) return {}
  const width = columns[Math.min(at, columns.length - 1)]
  return {
    columns: [...columns.slice(0, at), width, ...columns.slice(at)],
    cells: cellsOf(item).map((row) => [...row.slice(0, at), {}, ...row.slice(at)]),
  }
}

/** The grid without a row; the last row stays. */
export function withoutRow(item: BoardItem, at: number): Partial<BoardItem> {
  const cells = cellsOf(item)
  return cells.length > 1 ? { cells: cells.filter((_, i) => i !== at) } : {}
}

/** The grid without a column; the last column stays. */
export function withoutColumn(item: BoardItem, at: number): Partial<BoardItem> {
  const columns = columnsOf(item)
  if (columns.length <= 1) return {}
  return { columns: columns.filter((_, i) => i !== at), cells: cellsOf(item).map((row) => row.filter((_, i) => i !== at)) }
}

/** The grid with one cell's fill set (none for `none`). */
export function withCellFill(item: BoardItem, row: number, column: number, fill: string): Partial<BoardItem> {
  return { cells: cellsOf(item).map((cells, r) => cells.map((cell, c) => (r === row && c === column ? { ...cell, fill: fill === 'none' ? undefined : fill } : cell))) }
}

/** A new grid's cells: `rows` × `columns`, empty. */
export const emptyCells = (rows: number, columns: number): GridCell[][] => Array.from({ length: rows }, () => Array.from({ length: columns }, () => ({})))

/**
 * A grid (W6 D3): a title, then rows of cells holding rich text. Column widths are proportions of its width, dragged
 * at the column lines; each row is as tall as its tallest cell, and the grid as tall as its rows. The first row can be
 * a header (tinted).
 */
export const gridType: ItemTypeDefinition = {
  type: 'grid',
  defaultSize: { w: 480, h: TITLE_HEIGHT + 3 * 40 },
  create: () => ({ cells: emptyCells(3, 3), columns: [1, 1, 1], header: true, style: { fill: 'white', fontSize: 's', align: 'left' } }),
  draw(item, env) {
    const { ctx, host } = env
    const fill = (item.style as { fill?: string } | undefined)?.fill ?? 'white'
    fillWith(item, env, fill, { x: 0, y: 0, w: item.w, h: item.h })
    const fit = { layout: env.layout, measure: env.measure, family: host.fontFamily }
    const rows = rowEdges(item, fit)
    const columns = columnEdges(item)
    const cells = cellsOf(item)
    const ink = inkOn(host.color, fill)

    cells.forEach((row, r) =>
      row.forEach((cell, c) => {
        const box = { x: columns[c], y: rows[r], w: columns[c + 1] - columns[c], h: rows[r + 1] - rows[r] }
        if (cell.fill) fillWith(item, env, cell.fill, box)
        else if (r === 0 && hasHeader(item)) {
          ctx.fillStyle = 'rgba(127, 127, 127, 0.16)'
          ctx.fillRect(box.x, box.y, box.w, box.h)
        }
      }),
    )

    // The lines: the border, under the title, between rows and columns.
    ctx.strokeStyle = host.color('gray')
    ctx.lineWidth = 1 / env.zoom
    ctx.beginPath()
    for (const y of rows.slice(0, -1)) {
      ctx.moveTo(0, y)
      ctx.lineTo(item.w, y)
    }
    for (const x of columns.slice(1, -1)) {
      ctx.moveTo(x, TITLE_HEIGHT)
      ctx.lineTo(x, item.h)
    }
    ctx.rect(0, 0, item.w, item.h)
    ctx.stroke()

    const title = titleOf(item)
    if (title && 16 * env.zoom >= MIN_SCREEN_SIZE) {
      ctx.save()
      ctx.beginPath()
      ctx.rect(0, 0, item.w, TITLE_HEIGHT)
      ctx.clip()
      ctx.fillStyle = ink
      ctx.font = `600 16px ${familyOf(item.style, host.fontFamily)}`
      ctx.textAlign = 'left'
      ctx.textBaseline = 'middle'
      ctx.fillText(title, CELL_PADDING + 4, TITLE_HEIGHT / 2)
      ctx.restore()
    }
    cells.forEach((row, r) =>
      row.forEach((cell, c) => {
        if (Array.isArray(cell.text) && cell.text.length)
          drawText(item, textBox(columns, c, rows[r], rows[r + 1] - rows[r]), cell.fill ?? fill, env, cell.text, true)
      }),
    )
  },
  hitTest: (item, p, tolerance) => p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance,
  textBox: () => null,
  sections(item, fit) {
    const rows = rowEdges(item, fit)
    const columns = columnEdges(item)
    const slots: TextSlot[] = [{ key: TITLE_SLOT, box: { x: CELL_PADDING, y: 0, w: Math.max(1, item.w - CELL_PADDING * 2), h: TITLE_HEIGHT } }]
    cellsOf(item).forEach((row, r) => row.forEach((_, c) => slots.push({ key: cellKey(r, c), box: textBox(columns, c, rows[r], rows[r + 1] - rows[r]) })))
    return slots
  },
  slotText(item, key) {
    if (key === TITLE_SLOT) return richText(titleOf(item))
    const at = cellOf(key)
    return at ? cellsOf(item)[at.row]?.[at.column]?.text : undefined
  },
  withSlotText(item, key, text) {
    if (key === TITLE_SLOT) return { title: plainText(text).replace(/\n/g, ' ') || undefined }
    const at = cellOf(key)
    if (!at) return {}
    return { cells: cellsOf(item).map((row, r) => row.map((cell, c) => (r === at.row && c === at.column ? { ...cell, text: text.length ? text : undefined } : cell))) }
  },
  styles: ['fill', 'fillOpacity', 'fontSize', 'font', 'align', 'header'],
  connectable: true,
  autoHeight: true,
  fitHeight: (item, fit) => Math.ceil(rowEdges(item, fit).at(-1)!),
  divider: {
    at(item, p, tolerance) {
      if (p.y < TITLE_HEIGHT || p.y > item.h) return null
      const edges = columnEdges(item)
      for (let i = 1; i < edges.length - 1; i++) if (Math.abs(p.x - edges[i]) <= tolerance) return i - 1
      return null
    },
    cursor: () => 'col-resize',
    move(item, index, p) {
      const edges = columnEdges(item)
      const at = Math.min(Math.max(p.x, edges[index] + MIN_COLUMN), edges[index + 2] - MIN_COLUMN)
      // As board units: they add up to the width, and stay proportions when the grid is resized.
      return { columns: edges.slice(1).map((edge, i) => Math.round(i === index ? at - edges[i] : i === index + 1 ? edge - at : edge - edges[i])) }
    },
  },
}

export const registerGrid = (): void => registerItemType(gridType)
