import type { Point, Rect } from '../geometry'
import type { BoardItem, ItemData } from '../model'
import { registerItemType, type ItemTypeDefinition, type TextFit, type TextSlot } from '../registry'
import type { RichText } from '../text'
import { familyOf, fontSizeOf, LINE_HEIGHT, linesHeight } from '../textLayout'
import { drawText, fillWith, inkOn, textLayout } from './drawText'

/** A cell: rich text like a sticky's, and its own fill. */
export interface GridCell {
  text?: RichText
  fill?: string
}

export const TITLE_KEY = 'title'
export const TITLE_HEIGHT = 40
export const CELL_PADDING = 8
export const MIN_COLUMN = 40
export const MAX_ROWS = 50
export const MAX_COLUMNS = 20
const MIN_SCREEN_SIZE = 4

const cellKey = (row: number, column: number): string => `${row}:${column}`

/** A slot's row and column. */
function cellOf(key: string): { row: number; column: number } | null {
  const m = /^(\d+):(\d+)$/.exec(key)
  return m ? { row: Number(m[1]), column: Number(m[2]) } : null
}

/** The columns' widths, as proportions of the grid's width (a resize keeps them). */
export function columnsOf(item: BoardItem): number[] {
  const columns = Array.isArray(item.data.columns) ? (item.data.columns as unknown[]).filter((c): c is number => typeof c === 'number' && c > 0) : []
  return columns.length ? columns : [1]
}

/** The rows of cells, each as wide as the columns (missing cells read as empty). */
export function cellsOf(item: BoardItem): GridCell[][] {
  const columns = columnsOf(item).length
  const rows = Array.isArray(item.data.cells) ? (item.data.cells as unknown[]) : []
  const cells = rows.map((row) => {
    const list = Array.isArray(row) ? (row as GridCell[]) : []
    return Array.from({ length: columns }, (_, c) => (list[c] && typeof list[c] === 'object' ? list[c] : {}))
  })
  return cells.length ? cells : [Array.from({ length: columns }, () => ({}))]
}

const titleOf = (item: BoardItem): string => (typeof item.data.title === 'string' ? item.data.title : '')
const fillOf = (item: BoardItem): string => String(item.data.style?.fill ?? 'white')

/** Where the column lines fall across the grid: `columns + 1` edges from 0 to its width. */
function columnEdges(item: BoardItem): number[] {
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

/** The grid as one cell's text is laid out: the cell's text, the grid's style. */
const withText = (item: BoardItem, text: RichText | undefined): BoardItem => ({ ...item, data: { ...item.data, text } })

/** The smallest a row can be: one line of the grid's text. */
const minRow = (item: BoardItem): number => Math.ceil(fontSizeOf(item.data.style) * LINE_HEIGHT + CELL_PADDING * 2)

/** Where the row lines fall down the grid, from under the title: each row as tall as its tallest cell's text. */
function rowEdges(item: BoardItem, fit: TextFit): number[] {
  const columns = columnEdges(item)
  const size = fontSizeOf(item.data.style)
  const edges = [TITLE_HEIGHT]
  for (const row of cellsOf(item)) {
    let tallest = minRow(item)
    row.forEach((cell, c) => {
      if (!Array.isArray(cell.text) || !cell.text.length) return
      const { lines } = textLayout(withText(item, cell.text), textBox(columns, c, 0, Infinity), fit.layout, fit.measure, fit.family)
      tallest = Math.max(tallest, Math.ceil(linesHeight(lines, size) + CELL_PADDING * 2))
    })
    edges.push(edges[edges.length - 1] + tallest)
  }
  return edges
}

/** The grid's cells with one changed. */
const withCell = (item: BoardItem, row: number, column: number, change: (cell: GridCell) => GridCell): ItemData => ({
  ...item.data,
  cells: cellsOf(item).map((cells, r) => cells.map((cell, c) => (r === row && c === column ? change(cell) : cell))),
})

/** A new grid's cells: `rows` × `columns`, empty. */
const emptyCells = (rows: number, columns: number): GridCell[][] => Array.from({ length: rows }, () => Array.from({ length: columns }, () => ({})))

/**
 * A grid: a title, then rows of cells holding rich text. Column widths are proportions of its width, dragged at the
 * column lines; each row is as tall as its tallest cell, and the grid as tall as its rows. The first row can be a
 * header (tinted).
 */
export const gridType: ItemTypeDefinition = {
  type: 'grid',
  defaultSize: { w: 480, h: TITLE_HEIGHT + 3 * 40 },
  create: () => ({ title: '', cells: emptyCells(3, 3), columns: [1, 1, 1], header: true, style: { fill: 'white', fontSize: 's', align: 'left' } }),
  draw(item, env) {
    const { ctx, host } = env
    const fill = fillOf(item)
    fillWith(item, env, fill, { x: 0, y: 0, w: item.w, h: item.h })
    const fit = { layout: env.layout, measure: env.measure, family: host.fontFamily }
    const rows = rowEdges(item, fit)
    const columns = columnEdges(item)
    const cells = cellsOf(item)

    cells.forEach((row, r) =>
      row.forEach((cell, c) => {
        const box = { x: columns[c], y: rows[r], w: columns[c + 1] - columns[c], h: rows[r + 1] - rows[r] }
        if (cell.fill) fillWith(item, env, cell.fill, box)
        else if (r === 0 && item.data.header === true) {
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
      ctx.fillStyle = inkOn(host.color, fill)
      ctx.font = `600 16px ${familyOf(item.data.style, host.fontFamily)}`
      ctx.textAlign = 'left'
      ctx.textBaseline = 'middle'
      ctx.fillText(title, CELL_PADDING + 4, TITLE_HEIGHT / 2)
      ctx.restore()
    }
    cells.forEach((row, r) =>
      row.forEach((cell, c) => {
        if (Array.isArray(cell.text) && cell.text.length)
          drawText(withText(item, cell.text), textBox(columns, c, rows[r], rows[r + 1] - rows[r]), cell.fill ?? fill, env, true)
      }),
    )
  },
  hitTest: (item, p, tolerance) => p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance,
  textBox: () => null,
  slots(item, fit) {
    const rows = rowEdges(item, fit)
    const columns = columnEdges(item)
    const slots: TextSlot[] = []
    cellsOf(item).forEach((row, r) => row.forEach((_, c) => slots.push({ key: cellKey(r, c), box: textBox(columns, c, rows[r], rows[r + 1] - rows[r]) })))
    return slots
  },
  slotText(item, key) {
    const at = cellOf(key)
    return at ? cellsOf(item)[at.row]?.[at.column]?.text : undefined
  },
  withSlotText(item, key, text) {
    const at = cellOf(key)
    if (!at) return item.data
    return withCell(item, at.row, at.column, ({ fill }) => (text.length ? { text, fill } : { fill }))
  },
  titles: (item) => [{ key: TITLE_KEY, box: { x: 0, y: 0, w: item.w, h: TITLE_HEIGHT } }],
  titleText: titleOf,
  withTitle: (item, _key, title) => ({ ...item.data, title: title.replace(/\n/g, ' ') }),
  styles: ['fill', 'fillOpacity', 'fontSize', 'font', 'align', 'header', 'addRow', 'removeRow', 'addColumn', 'removeColumn'],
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
    move(item, index, p: Point) {
      const edges = columnEdges(item)
      const at = Math.min(Math.max(p.x, edges[index] + MIN_COLUMN), edges[index + 2] - MIN_COLUMN)
      // As board units: they add up to the width, and stay proportions when the grid is resized.
      const columns = edges.slice(1).map((edge, i) => Math.round(i === index ? at - edges[i] : i === index + 1 ? edge - at : edge - edges[i]))
      return { ...item.data, columns }
    },
  },
  // ponytail: rows and columns are added and removed at the end; per-cell insert needs a selected cell.
  commands: {
    header: (item, value) => ({ ...item.data, header: value === true }),
    addRow: (item) => (cellsOf(item).length >= MAX_ROWS ? item.data : { ...item.data, cells: [...cellsOf(item), columnsOf(item).map(() => ({}))] }),
    removeRow: (item) => (cellsOf(item).length <= 1 ? item.data : { ...item.data, cells: cellsOf(item).slice(0, -1) }),
    addColumn(item) {
      const columns = columnsOf(item)
      if (columns.length >= MAX_COLUMNS) return item.data
      return { ...item.data, columns: [...columns, columns.at(-1)!], cells: cellsOf(item).map((row) => [...row, {}]) }
    },
    removeColumn(item) {
      const columns = columnsOf(item)
      if (columns.length <= 1) return item.data
      return { ...item.data, columns: columns.slice(0, -1), cells: cellsOf(item).map((row) => row.slice(0, -1)) }
    },
  },
}

export const registerGrid = (): void => registerItemType(gridType)
