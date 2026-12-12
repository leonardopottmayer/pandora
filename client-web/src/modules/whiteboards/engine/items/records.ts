import type { Point, Rect } from '../geometry'
import type { BoardItem, ItemData } from '../model'
import { newId } from '../model'
import { registerItemType, type DrawEnv, type ItemTypeDefinition } from '../registry'
import { familyOf, fontSizeOf } from '../textLayout'
import { fillWith, inkOn } from './drawText'

export type RecordsView = 'table' | 'kanban' | 'timeline' | 'matrix'
export const RECORDS_VIEWS: RecordsView[] = ['table', 'kanban', 'timeline', 'matrix']
export type FieldType = 'text' | 'number' | 'select' | 'tags' | 'date' | 'checkbox'
export const FIELD_TYPES: FieldType[] = ['text', 'number', 'select', 'tags', 'date', 'checkbox']
export type TimelineScale = 'day' | 'week' | 'month'
export const TIMELINE_SCALES: TimelineScale[] = ['day', 'week', 'month']

export interface FieldOption {
  id: string
  name: string
  color?: string
}
export interface RecordField {
  id: string
  name: string
  type: FieldType
  options?: FieldOption[]
}
export interface RecordRow {
  id: string
  values: Record<string, unknown>
}

export const MAX_FIELDS = 20
export const MAX_OPTIONS = 30
export const MAX_RECORDS = 500
export const OPTION_COLORS = ['gray', 'blue', 'green', 'yellow', 'orange', 'red', 'purple', 'pink', 'cyan', 'lime']

const TITLE_HEIGHT = 40
const PAD = 12
const GAP = 8
const MIN_SCREEN_SIZE = 4
const DAY = 86_400_000

// --- data ------------------------------------------------------------------------------------------------------

export const viewOf = (item: BoardItem): RecordsView => (RECORDS_VIEWS.includes(item.data.view as RecordsView) ? (item.data.view as RecordsView) : 'table')
export const fieldsOf = (item: BoardItem): RecordField[] =>
  (Array.isArray(item.data.fields) ? (item.data.fields as RecordField[]) : []).filter((f) => f && typeof f.id === 'string' && FIELD_TYPES.includes(f.type))
export const recordsOf = (item: BoardItem): RecordRow[] =>
  (Array.isArray(item.data.records) ? (item.data.records as RecordRow[]) : []).filter((r) => r && typeof r.id === 'string').map((r) => ({ id: r.id, values: r.values ?? {} }))

type Settings = Record<string, unknown>
const settingsOf = (item: BoardItem, key: 'kanban' | 'timeline' | 'matrix'): Settings => (item.data[key] && typeof item.data[key] === 'object' ? (item.data[key] as Settings) : {})

/** The field a view setting names, if it is of the type; else the first field of the type (`skip` left out). */
function pick(fields: RecordField[], id: unknown, type: FieldType, skip?: RecordField): RecordField | undefined {
  return fields.find((f) => f.id === id && f.type === type) ?? (id === undefined ? fields.find((f) => f.type === type && f !== skip) : undefined)
}

export const nameField = (item: BoardItem): RecordField | undefined => fieldsOf(item)[0]
export const kanbanGroup = (item: BoardItem): RecordField | undefined => pick(fieldsOf(item), settingsOf(item, 'kanban').group, 'select')
export function timelineFields(item: BoardItem): { start?: RecordField; end?: RecordField; group?: RecordField; scale: TimelineScale } {
  const fields = fieldsOf(item)
  const s = settingsOf(item, 'timeline')
  const start = pick(fields, s.start, 'date')
  const end = pick(fields, s.end, 'date', start)
  const group = typeof s.group === 'string' ? pick(fields, s.group, 'select') : undefined
  const scale = TIMELINE_SCALES.includes(s.scale as TimelineScale) ? (s.scale as TimelineScale) : 'week'
  return { start, end, group, scale }
}
export function matrixFields(item: BoardItem): { x?: RecordField; y?: RecordField; max: number; labels: string[] } {
  const fields = fieldsOf(item)
  const s = settingsOf(item, 'matrix')
  const x = pick(fields, s.x, 'number')
  const y = pick(fields, s.y, 'number', x)
  const max = typeof s.max === 'number' && s.max > 0 ? s.max : 10
  const labels = Array.isArray(s.labels) && s.labels.length === 4 ? s.labels.map(String) : ['', '', '', '']
  return { x, y, max, labels }
}

export const nameOf = (item: BoardItem, record: RecordRow): string => {
  const field = nameField(item)
  const value = field ? record.values[field.id] : undefined
  return typeof value === 'string' ? value : ''
}
const optionOf = (field: RecordField, id: unknown): FieldOption | undefined => field.options?.find((o) => o.id === id)
const numberOf = (value: unknown): number | null => (typeof value === 'number' && Number.isFinite(value) ? value : null)

/** A date `YYYY-MM-DD` as whole days since 1970 (UTC); null when it is not one. */
export function dayOf(value: unknown): number | null {
  if (typeof value !== 'string' || !/^\d{4}-\d{2}-\d{2}$/.test(value)) return null
  const [y, m, d] = value.split('-').map(Number)
  const time = Date.UTC(y, m - 1, d)
  return new Date(time).getUTCDate() === d ? time / DAY : null
}
export const dateOf = (day: number): string => new Date(day * DAY).toISOString().slice(0, 10)

const formatNumber = (v: number) => new Intl.NumberFormat(undefined, { maximumFractionDigits: 2 }).format(v)
const formatDay = (day: number, options: Intl.DateTimeFormatOptions) => new Intl.DateTimeFormat(undefined, { ...options, timeZone: 'UTC' }).format(new Date(day * DAY))

/** A value as a table cell or a card shows it in text (select and tags are drawn as chips instead). */
export function valueText(field: RecordField, value: unknown): string {
  switch (field.type) {
    case 'text':
      return typeof value === 'string' ? value : ''
    case 'number':
      return numberOf(value) === null ? '' : formatNumber(value as number)
    case 'date': {
      const day = dayOf(value)
      if (day === null) return ''
      // The year only when it is not this one: cells and cards are narrow.
      const year = new Date(day * DAY).getUTCFullYear() !== new Date().getUTCFullYear()
      return formatDay(day, { day: '2-digit', month: 'short', ...(year ? { year: 'numeric' } : {}) })
    }
    case 'select':
      return optionOf(field, value)?.name ?? ''
    case 'tags':
      return Array.isArray(value) ? value.map((id) => optionOf(field, id)?.name ?? '').filter(Boolean).join(', ') : ''
    case 'checkbox':
      return value === true ? '✓' : ''
  }
}

// --- drawing helpers -------------------------------------------------------------------------------------------

interface Paint {
  env: DrawEnv
  fs: number
  family: string
  ink: string
  faint: string
  readable: boolean
}

function paint(item: BoardItem, env: DrawEnv): Paint {
  const fs = Math.round(fontSizeOf(item.data.style) * 0.8)
  return {
    env,
    fs,
    family: familyOf(item.data.style, env.host.fontFamily),
    ink: inkOn(env.host.color, 'white'),
    faint: env.host.color('gray'),
    readable: !env.lod && fs * env.zoom >= MIN_SCREEN_SIZE,
  }
}

/** Text cut with an ellipsis to fit `width`. */
function fit(p: Paint, text: string, width: number, font: string): string {
  if (width <= 0) return ''
  if (p.env.measure(text, font) <= width) return text
  let lo = 0
  let hi = text.length
  while (lo < hi) {
    const mid = Math.ceil((lo + hi) / 2)
    if (p.env.measure(text.slice(0, mid) + '…', font) <= width) lo = mid
    else hi = mid - 1
  }
  return lo ? text.slice(0, lo) + '…' : ''
}

function label(p: Paint, text: string, x: number, y: number, width: number, o: { bold?: boolean; align?: CanvasTextAlign; color?: string; size?: number } = {}) {
  if (!p.readable || !text) return
  const { ctx } = p.env
  const font = `${o.bold ? '600 ' : ''}${o.size ?? p.fs}px ${p.family}`
  ctx.font = font
  ctx.fillStyle = o.color ?? p.ink
  ctx.textAlign = o.align ?? 'left'
  ctx.textBaseline = 'middle'
  ctx.fillText(fit(p, text, width, font), x, y)
}

/** A rounded chip in an option's color with its name; returns its width. */
function chip(p: Paint, option: FieldOption, x: number, y: number, maxWidth: number): number {
  const { ctx, host } = p.env
  const size = Math.round(p.fs * 0.85)
  const font = `${size}px ${p.family}`
  const text = fit(p, option.name, maxWidth - 12, font)
  const w = Math.min(maxWidth, p.env.measure(text, font) + 12)
  const h = size + 8
  if (w <= 12) return 0
  ctx.save()
  ctx.globalAlpha *= 0.3
  ctx.fillStyle = host.color(option.color ?? 'gray')
  ctx.beginPath()
  ctx.roundRect(x, y - h / 2, w, h, h / 2)
  ctx.fill()
  ctx.restore()
  label(p, text, x + 6, y, w - 12, { size })
  return w
}

/** A value drawn in a cell or a card line from `x`, at most `width` wide. */
function drawValue(p: Paint, field: RecordField, value: unknown, x: number, y: number, width: number) {
  if (field.type === 'select' || field.type === 'tags') {
    const ids = field.type === 'select' ? [value] : Array.isArray(value) ? value : []
    let at = x
    for (const id of ids) {
      const option = optionOf(field, id)
      if (!option || at >= x + width - 12) continue
      at += chip(p, option, at, y, x + width - at) + 4
    }
    return
  }
  if (field.type === 'checkbox') {
    const { ctx } = p.env
    const s = Math.round(p.fs * 0.9)
    ctx.strokeStyle = p.faint
    ctx.lineWidth = 1.5
    ctx.strokeRect(x, y - s / 2, s, s)
    if (value === true) {
      ctx.strokeStyle = p.ink
      ctx.beginPath()
      ctx.moveTo(x + s * 0.2, y)
      ctx.lineTo(x + s * 0.42, y + s * 0.25)
      ctx.lineTo(x + s * 0.8, y - s * 0.25)
      ctx.stroke()
    }
    return
  }
  const right = field.type === 'number'
  label(p, valueText(field, value), right ? x + width : x, y, width, { align: right ? 'right' : 'left' })
}

function line(ctx: CanvasRenderingContext2D, x1: number, y1: number, x2: number, y2: number) {
  ctx.beginPath()
  ctx.moveTo(x1, y1)
  ctx.lineTo(x2, y2)
  ctx.stroke()
}

// --- table -----------------------------------------------------------------------------------------------------

const rowHeight = (item: BoardItem) => Math.round(fontSizeOf(item.data.style) * 0.8 * 2.2)

function columnEdges(item: BoardItem, fields: RecordField[]): number[] {
  // The name column takes two shares, the others one.
  const shares = fields.map((_, i) => (i === 0 ? 2 : 1))
  const total = shares.reduce((a, b) => a + b, 0) || 1
  const edges = [0]
  shares.forEach((s) => edges.push(edges.at(-1)! + (item.w * s) / total))
  return edges
}

function drawTable(item: BoardItem, p: Paint) {
  const { ctx } = p.env
  const fields = fieldsOf(item)
  const records = recordsOf(item)
  const rh = rowHeight(item)
  const edges = columnEdges(item, fields)
  ctx.fillStyle = 'rgba(127, 127, 127, 0.16)'
  ctx.fillRect(0, TITLE_HEIGHT, item.w, rh)
  ctx.strokeStyle = p.faint
  ctx.lineWidth = 1 / p.env.zoom
  for (let r = 0; r <= records.length + 1; r++) line(ctx, 0, TITLE_HEIGHT + r * rh, item.w, TITLE_HEIGHT + r * rh)
  for (const x of edges.slice(1, -1)) line(ctx, x, TITLE_HEIGHT, x, TITLE_HEIGHT + (records.length + 1) * rh)
  fields.forEach((f, c) => label(p, f.name, edges[c] + 8, TITLE_HEIGHT + rh / 2, edges[c + 1] - edges[c] - 16, { bold: true }))
  records.forEach((record, r) => {
    const y = TITLE_HEIGHT + (r + 1.5) * rh
    fields.forEach((f, c) => drawValue(p, f, record.values[f.id], edges[c] + 8, y, edges[c + 1] - edges[c] - 16))
  })
}

// --- kanban ----------------------------------------------------------------------------------------------------

const NO_VALUE = ''
const headerHeight = (item: BoardItem) => rowHeight(item) + 4
const cardHeight = (item: BoardItem) => Math.round(fontSizeOf(item.data.style) * 0.8 * 3.6)

/** The kanban's columns: the group field's options, then "no value" when a record has none (or there is no field). */
function kanbanColumns(item: BoardItem): { id: string; option?: FieldOption; records: number[] }[] {
  const group = kanbanGroup(item)
  const records = recordsOf(item)
  const columns: { id: string; option?: FieldOption; records: number[] }[] = (group?.options ?? []).map((o) => ({ id: o.id, option: o, records: [] }))
  const loose: number[] = []
  records.forEach((r, i) => {
    const column = group ? columns.find((c) => c.id === r.values[group.id]) : undefined
    if (column) column.records.push(i)
    else loose.push(i)
  })
  if (loose.length || !columns.length) columns.push({ id: NO_VALUE, records: loose })
  return columns
}

function kanbanBox(item: BoardItem, count: number, c: number): Rect {
  const w = (item.w - GAP * (count + 1)) / count
  return { x: GAP + c * (w + GAP), y: TITLE_HEIGHT, w, h: item.h - TITLE_HEIGHT - GAP }
}
const cardBox = (item: BoardItem, column: Rect, slot: number): Rect => ({
  x: column.x + 6,
  y: column.y + headerHeight(item) + slot * (cardHeight(item) + GAP),
  w: column.w - 12,
  h: cardHeight(item),
})

/** The fields a card shows under the name: the first date and the first tags. */
const cardFields = (item: BoardItem): RecordField[] =>
  [fieldsOf(item).find((f) => f.type === 'date'), fieldsOf(item).find((f) => f.type === 'tags')].filter((f): f is RecordField => !!f)

function drawKanban(item: BoardItem, p: Paint) {
  const { ctx, host } = p.env
  const columns = kanbanColumns(item)
  const records = recordsOf(item)
  const extra = cardFields(item)
  columns.forEach((column, c) => {
    const box = kanbanBox(item, columns.length, c)
    ctx.fillStyle = 'rgba(127, 127, 127, 0.1)'
    ctx.beginPath()
    ctx.roundRect(box.x, box.y, box.w, box.h, 6)
    ctx.fill()
    const hy = box.y + headerHeight(item) / 2
    ctx.fillStyle = host.color(column.option?.color ?? 'gray')
    ctx.beginPath()
    ctx.arc(box.x + 14, hy, 5, 0, Math.PI * 2)
    ctx.fill()
    label(p, `${column.option?.name ?? '—'}  ${column.records.length}`, box.x + 26, hy, box.w - 34, { bold: true })
    column.records.forEach((index, slot) => {
      const card = cardBox(item, box, slot)
      if (card.y + card.h > item.h) return
      ctx.fillStyle = host.color('white')
      ctx.strokeStyle = p.faint
      ctx.lineWidth = 1 / p.env.zoom
      ctx.beginPath()
      ctx.roundRect(card.x, card.y, card.w, card.h, 6)
      ctx.fill()
      ctx.stroke()
      const record = records[index]
      label(p, nameOf(item, record), card.x + 10, card.y + card.h * 0.32, card.w - 20, { bold: true })
      let x = card.x + 10
      for (const f of extra) {
        const value = record.values[f.id]
        if (f.type === 'date') {
          const text = valueText(f, value)
          if (!text) continue
          label(p, text, x, card.y + card.h * 0.72, card.w - 20, { color: p.faint, size: Math.round(p.fs * 0.85) })
          x += p.env.measure(text, `${Math.round(p.fs * 0.85)}px ${p.family}`) + 8
        } else drawValue(p, f, value, x, card.y + card.h * 0.72, card.x + card.w - 10 - x)
      }
    })
  })
}

const kanbanHeight = (item: BoardItem) => {
  const most = Math.max(1, ...kanbanColumns(item).map((c) => c.records.length))
  return TITLE_HEIGHT + headerHeight(item) + most * (cardHeight(item) + GAP) + GAP * 2
}

/** The record moved to the column and slot under `p`: its group value changes and it takes that place in the list. */
export function moveCard(item: BoardItem, index: number, p: Point): ItemData {
  const group = kanbanGroup(item)
  const columns = kanbanColumns(item)
  const records = recordsOf(item)
  const record = records[index]
  if (!group || !record) return item.data
  // The first column whose right side is past the point; the last one past them all.
  const c = columns.findIndex((_, i) => {
    const box = kanbanBox(item, columns.length, i)
    return p.x < box.x + box.w + GAP / 2
  })
  const column = columns[c === -1 ? columns.length - 1 : c]
  const others = column.records.filter((i) => i !== index)
  const slot = Math.max(0, Math.min(others.length, Math.floor((p.y - TITLE_HEIGHT - headerHeight(item)) / (cardHeight(item) + GAP) + 0.5)))
  const values = { ...record.values }
  if (column.id === NO_VALUE) delete values[group.id]
  else values[group.id] = column.id
  const moved = { ...record, values }
  const rest = records.filter((_, i) => i !== index)
  // Before the record now in that slot, or after the column's last one, or at the end.
  const before = others[slot] !== undefined ? rest.indexOf(records[others[slot]]) : others.length ? rest.indexOf(records[others.at(-1)!]) + 1 : rest.length
  rest.splice(before, 0, moved)
  return { ...item.data, records: rest }
}

function cardAt(item: BoardItem, p: Point): number | null {
  const columns = kanbanColumns(item)
  for (let c = 0; c < columns.length; c++) {
    const box = kanbanBox(item, columns.length, c)
    for (let slot = 0; slot < columns[c].records.length; slot++) {
      const card = cardBox(item, box, slot)
      if (p.x >= card.x && p.x <= card.x + card.w && p.y >= card.y && p.y <= card.y + card.h) return columns[c].records[slot]
    }
  }
  return null
}

// --- timeline --------------------------------------------------------------------------------------------------

interface TimelineLayout {
  left: number
  top: number
  rh: number
  first: number
  perDay: number
  rows: { record?: number; group?: FieldOption | null; y: number }[]
}

function timelineLayout(item: BoardItem): TimelineLayout {
  const { start, end, group, scale } = timelineFields(item)
  const records = recordsOf(item)
  const rh = rowHeight(item) + 4
  const left = Math.min(220, Math.round(item.w * 0.28))
  const top = TITLE_HEIGHT + rh
  const placed = records.map((r, i) => ({ i, from: start ? dayOf(r.values[start.id]) : null, to: end ? dayOf(r.values[end.id]) : null })).filter((r) => r.from !== null)
  const today = Math.floor(Date.now() / DAY)
  const firstDay = placed.length ? Math.min(...placed.map((r) => r.from!)) : today
  const lastDay = placed.length ? Math.max(...placed.map((r) => Math.max(r.from!, r.to ?? r.from!))) : today + 14
  const pad = scale === 'day' ? 1 : scale === 'week' ? 3 : 7
  const first = firstDay - pad
  const days = Math.max(7, lastDay + 1 + pad - first)
  const rows: TimelineLayout['rows'] = []
  let y = top
  if (group) {
    const order: (FieldOption | null)[] = [...(group.options ?? []), null]
    for (const option of order) {
      const inGroup = placed.filter((r) => (optionOf(group, records[r.i].values[group.id]) ?? null) === option)
      if (!inGroup.length) continue
      rows.push({ group: option, y })
      y += rh
      for (const r of inGroup) {
        rows.push({ record: r.i, y })
        y += rh
      }
    }
  } else
    for (const r of placed) {
      rows.push({ record: r.i, y })
      y += rh
    }
  return { left, top, rh, first, perDay: (item.w - left - PAD) / days, rows }
}

const xOfDay = (l: TimelineLayout, day: number) => l.left + (day - l.first) * l.perDay

function drawTimeline(item: BoardItem, p: Paint) {
  const { ctx, host } = p.env
  const { start, end, group, scale } = timelineFields(item)
  const records = recordsOf(item)
  const l = timelineLayout(item)
  const bottom = Math.max(l.top + l.rh, l.rows.length ? l.rows.at(-1)!.y + l.rh : 0)
  const lastDay = l.first + (item.w - l.left - PAD) / l.perDay

  // The axis: a tick each day, each Monday or each first of the month, labels where they fit.
  ctx.strokeStyle = p.faint
  ctx.lineWidth = 1 / p.env.zoom
  let lastLabel = -Infinity
  for (let day = Math.ceil(l.first); day <= lastDay; day++) {
    const date = new Date(day * DAY)
    const tick = scale === 'day' || (scale === 'week' && date.getUTCDay() === 1) || (scale === 'month' && date.getUTCDate() === 1)
    if (!tick) continue
    const x = xOfDay(l, day)
    ctx.save()
    ctx.globalAlpha *= 0.4
    line(ctx, x, l.top, x, bottom)
    ctx.restore()
    const text = formatDay(day, scale === 'month' ? { month: 'short', year: '2-digit' } : { day: '2-digit', month: 'short' })
    const width = p.env.measure(text, `${p.fs}px ${p.family}`)
    if (x - lastLabel > width + 8) {
      label(p, text, x + 3, TITLE_HEIGHT + l.rh / 2, width + 2, { color: p.faint })
      lastLabel = x
    }
  }
  line(ctx, 0, l.top, item.w, l.top)
  line(ctx, l.left, TITLE_HEIGHT, l.left, bottom)

  // Today, when it is in view.
  const today = Math.floor(Date.now() / DAY)
  if (today >= l.first && today <= lastDay) {
    ctx.save()
    ctx.strokeStyle = host.color('red')
    ctx.lineWidth = 1.5
    line(ctx, xOfDay(l, today), TITLE_HEIGHT + l.rh * 0.6, xOfDay(l, today), bottom)
    ctx.restore()
  }

  for (const row of l.rows) {
    const cy = row.y + l.rh / 2
    if (row.record === undefined) {
      ctx.fillStyle = 'rgba(127, 127, 127, 0.1)'
      ctx.fillRect(0, row.y, item.w, l.rh)
      label(p, row.group?.name ?? '—', 8, cy, l.left - 16, { bold: true })
      continue
    }
    const record = records[row.record]
    label(p, nameOf(item, record), group ? 20 : 8, cy, l.left - (group ? 28 : 16))
    const from = start ? dayOf(record.values[start.id]) : null
    const to = end ? dayOf(record.values[end.id]) : null
    if (from === null) continue
    const color = host.color((group && optionOf(group, record.values[group.id])?.color) || 'blue')
    ctx.fillStyle = color
    if (to === null) {
      // A milestone: a diamond on its day.
      const x = xOfDay(l, from + 0.5)
      const r = l.rh * 0.32
      ctx.beginPath()
      ctx.moveTo(x, cy - r)
      ctx.lineTo(x + r, cy)
      ctx.lineTo(x, cy + r)
      ctx.lineTo(x - r, cy)
      ctx.closePath()
      ctx.fill()
    } else {
      const x = xOfDay(l, from)
      const w = Math.max(4, (Math.max(to, from) + 1 - from) * l.perDay)
      ctx.beginPath()
      ctx.roundRect(x, cy - l.rh * 0.3, w, l.rh * 0.6, 4)
      ctx.fill()
    }
  }
}

const timelineHeight = (item: BoardItem) => {
  const l = timelineLayout(item)
  return (l.rows.length ? l.rows.at(-1)!.y + l.rh : l.top + l.rh) + PAD
}

/** Index of a bar under a point: `record * 2`, plus 1 on its right end (stretches it). */
function barAt(item: BoardItem, p: Point, tolerance: number): number | null {
  const { start, end } = timelineFields(item)
  if (!start) return null
  const l = timelineLayout(item)
  const row = l.rows.find((r) => r.record !== undefined && p.y >= r.y && p.y <= r.y + l.rh)
  if (!row) return null
  const record = recordsOf(item)[row.record!]
  const from = dayOf(record.values[start.id])!
  const to = end ? dayOf(record.values[end.id]) : null
  const x0 = xOfDay(l, from)
  const x1 = to === null ? xOfDay(l, from + 1) : xOfDay(l, Math.max(to, from) + 1)
  if (to !== null && Math.abs(p.x - x1) <= Math.max(6, tolerance)) return row.record! * 2 + 1
  return p.x >= x0 - tolerance && p.x <= x1 + tolerance ? row.record! * 2 : null
}

/** The bar moved (or its end stretched) by the whole days between `start` and `p`. */
export function moveBar(item: BoardItem, index: number, p: Point, start: Point): ItemData {
  const fields = timelineFields(item)
  const records = recordsOf(item)
  const record = records[index >> 1]
  if (!fields.start || !record) return item.data
  const days = Math.round((p.x - start.x) / timelineLayout(item).perDay)
  const from = dayOf(record.values[fields.start.id])
  const to = fields.end ? dayOf(record.values[fields.end.id]) : null
  if (from === null) return item.data
  const values = { ...record.values }
  if (index & 1) {
    if (to === null || !fields.end) return item.data
    values[fields.end.id] = dateOf(Math.max(from, to + days))
  } else {
    values[fields.start.id] = dateOf(from + days)
    if (to !== null && fields.end) values[fields.end.id] = dateOf(to + days)
  }
  return { ...item.data, records: records.map((r, i) => (i === index >> 1 ? { ...r, values } : r)) }
}

// --- matrix ----------------------------------------------------------------------------------------------------

const matrixArea = (item: BoardItem): Rect => ({ x: PAD + 18, y: TITLE_HEIGHT, w: Math.max(1, item.w - PAD * 2 - 18), h: Math.max(1, item.h - TITLE_HEIGHT - PAD - 18) })
const DOT = 7

function pointOf(item: BoardItem, record: RecordRow): Point | null {
  const { x, y, max } = matrixFields(item)
  const vx = x ? numberOf(record.values[x.id]) : null
  const vy = y ? numberOf(record.values[y.id]) : null
  if (vx === null || vy === null) return null
  const a = matrixArea(item)
  const clamp = (v: number) => Math.max(0, Math.min(1, v / max))
  return { x: a.x + clamp(vx) * a.w, y: a.y + a.h - clamp(vy) * a.h }
}

function drawMatrix(item: BoardItem, p: Paint) {
  const { ctx, host } = p.env
  const a = matrixArea(item)
  const { x, y, labels } = matrixFields(item)
  ctx.strokeStyle = p.faint
  ctx.lineWidth = 1 / p.env.zoom
  ctx.strokeRect(a.x, a.y, a.w, a.h)
  ctx.lineWidth = 1.5 / p.env.zoom
  line(ctx, a.x + a.w / 2, a.y, a.x + a.w / 2, a.y + a.h)
  line(ctx, a.x, a.y + a.h / 2, a.x + a.w, a.y + a.h / 2)
  const big = Math.round(p.fs * 1.1)
  const corners: [number, number, CanvasTextAlign][] = [
    [a.x + 10, a.y + 16, 'left'],
    [a.x + a.w - 10, a.y + 16, 'right'],
    [a.x + 10, a.y + a.h - 16, 'left'],
    [a.x + a.w - 10, a.y + a.h - 16, 'right'],
  ]
  labels.forEach((text, i) => label(p, text, corners[i][0], corners[i][1], a.w / 2 - 20, { bold: true, color: p.faint, align: corners[i][2], size: big }))
  label(p, x ? `${x.name} →` : '', a.x + a.w, a.y + a.h + 10, a.w, { align: 'right', color: p.faint })
  if (y && p.readable) {
    ctx.save()
    ctx.translate(PAD + 6, a.y)
    ctx.rotate(-Math.PI / 2)
    label(p, `${y.name} →`, 0, 0, a.h, { align: 'right', color: p.faint })
    ctx.restore()
  }
  for (const record of recordsOf(item)) {
    const at = pointOf(item, record)
    if (!at) continue
    ctx.fillStyle = host.color('blue')
    ctx.beginPath()
    ctx.arc(at.x, at.y, DOT, 0, Math.PI * 2)
    ctx.fill()
    const right = at.x < a.x + a.w * 0.75
    label(p, nameOf(item, record), right ? at.x + DOT + 4 : at.x - DOT - 4, at.y, a.w * 0.3, { align: right ? 'left' : 'right' })
  }
}

function dotAt(item: BoardItem, p: Point, tolerance: number): number | null {
  const records = recordsOf(item)
  for (let i = records.length - 1; i >= 0; i--) {
    const at = pointOf(item, records[i])
    if (at && Math.hypot(at.x - p.x, at.y - p.y) <= DOT + Math.max(3, tolerance)) return i
  }
  return null
}

/** The record placed at `p`: both its numbers from the point, rounded to a hundredth of the axis. */
export function moveDot(item: BoardItem, index: number, p: Point): ItemData {
  const { x, y, max } = matrixFields(item)
  const records = recordsOf(item)
  if (!x || !y || !records[index]) return item.data
  const a = matrixArea(item)
  const step = 10 ** Math.floor(Math.log10(max) - 2)
  const value = (t: number) => Number((Math.round((Math.max(0, Math.min(1, t)) * max) / step) * step).toPrecision(12))
  const values = { ...records[index].values, [x.id]: value((p.x - a.x) / a.w), [y.id]: value((a.y + a.h - p.y) / a.h) }
  return { ...item.data, records: records.map((r, i) => (i === index ? { ...r, values } : r)) }
}

// --- editing (the side panel) ---------------------------------------------------------------------------------

/** The view settings with every reference to `fieldId` dropped (its type changed or it went). */
function dropReferences(data: ItemData, fieldId: string): ItemData {
  const out = { ...data }
  for (const key of ['kanban', 'timeline', 'matrix'] as const) {
    const settings = data[key] as Settings | undefined
    if (!settings || typeof settings !== 'object') continue
    out[key] = Object.fromEntries(Object.entries(settings).filter(([, v]) => v !== fieldId))
  }
  return out
}

const defaultOptions = (): FieldOption[] => [{ id: newId(), name: 'Option 1', color: OPTION_COLORS[0] }]

/** A field renamed, given options or turned to another type (its values go, they would not fit). */
export function withField(item: BoardItem, id: string, patch: Partial<RecordField>): ItemData {
  const fields = fieldsOf(item)
  const old = fields.find((f) => f.id === id)
  if (!old) return item.data
  let field: RecordField = { ...old, ...patch }
  let data = item.data
  if (patch.type && patch.type !== old.type) {
    field = { id, name: field.name, type: patch.type, ...(patch.type === 'select' || patch.type === 'tags' ? { options: old.options?.length ? old.options : defaultOptions() } : {}) }
    data = dropReferences(data, id)
    data = { ...data, records: recordsOf(item).map((r) => ({ ...r, values: Object.fromEntries(Object.entries(r.values).filter(([k]) => k !== id)) })) }
  }
  if (field.options) {
    // A select's or tags' values that name an option that went are dropped.
    const ids = new Set(field.options.map((o) => o.id))
    const keep = (v: unknown) => (field.type === 'select' ? (ids.has(v as string) ? v : undefined) : Array.isArray(v) ? v.filter((x) => ids.has(x)) : undefined)
    data = { ...data, records: (data.records as RecordRow[] ?? []).map((r) => (r.values[id] === undefined ? r : { ...r, values: { ...r.values, [id]: keep(r.values[id]) } })) }
  }
  return { ...data, fields: fields.map((f) => (f.id === id ? field : f)) }
}

export function addField(item: BoardItem): ItemData | null {
  const fields = fieldsOf(item)
  if (fields.length >= MAX_FIELDS) return null
  return { ...item.data, fields: [...fields, { id: newId(), name: `Field ${fields.length + 1}`, type: 'text' }] }
}

export function removeField(item: BoardItem, id: string): ItemData {
  const fields = fieldsOf(item)
  if (fields[0]?.id === id) return item.data
  const data = dropReferences(item.data, id)
  return {
    ...data,
    fields: fields.filter((f) => f.id !== id),
    records: recordsOf(item).map((r) => ({ ...r, values: Object.fromEntries(Object.entries(r.values).filter(([k]) => k !== id)) })),
  }
}

export const newOption = (field: RecordField): FieldOption | null =>
  (field.options?.length ?? 0) >= MAX_OPTIONS ? null : { id: newId(), name: `Option ${(field.options?.length ?? 0) + 1}`, color: OPTION_COLORS[(field.options?.length ?? 0) % OPTION_COLORS.length] }

/** A record's value set; an empty one (`undefined`, `''`, `[]`, `false`) is removed. */
export function withValue(item: BoardItem, recordId: string, fieldId: string, value: unknown): ItemData {
  const empty = value === undefined || value === null || value === '' || value === false || (Array.isArray(value) && !value.length)
  return {
    ...item.data,
    records: recordsOf(item).map((r) => {
      if (r.id !== recordId) return r
      const values = { ...r.values }
      if (empty) delete values[fieldId]
      else values[fieldId] = value
      return { ...r, values }
    }),
  }
}

export function addRecord(item: BoardItem): ItemData | null {
  const records = recordsOf(item)
  const name = nameField(item)
  if (records.length >= MAX_RECORDS || !name) return null
  return { ...item.data, records: [...records, { id: newId(), values: { [name.id]: `Item ${records.length + 1}` } }] }
}

export const removeRecord = (item: BoardItem, id: string): ItemData => ({ ...item.data, records: recordsOf(item).filter((r) => r.id !== id) })

/** A view setting changed; `undefined` removes it. */
export function withSetting(item: BoardItem, view: 'kanban' | 'timeline' | 'matrix', key: string, value: unknown): ItemData {
  const settings = { ...settingsOf(item, view) }
  if (value === undefined) delete settings[key]
  else settings[key] = value
  return { ...item.data, [view]: settings }
}

const YES = new Set(['x', '✓', 'yes', 'sim', 'true', '1', 'y', 's'])

/** A date typed the ISO way or the Brazilian one (`31/12/2026`); null when it is neither. */
export function readDate(cell: string): string | null {
  const text = cell.trim()
  const br = /^(\d{1,2})\/(\d{1,2})\/(\d{4})$/.exec(text)
  const iso = br ? `${br[3]}-${br[2].padStart(2, '0')}-${br[1].padStart(2, '0')}` : text
  return dayOf(iso) === null ? null : iso
}

/**
 * Rows pasted from a spreadsheet (tab-separated) as the records: the first row names the fields. A name that matches
 * a field (any case) fills it; another becomes a new field, a number or a date field when every cell reads as one.
 * Select and tags values match options by name, and new names become options. Null when it is not a table.
 */
export function pastedRecords(item: BoardItem, text: string, readNumber: (cell: string) => number | null): ItemData | null {
  const rows = text.replace(/\r/g, '').split('\n').filter((r) => r.trim()).map((r) => r.split('\t'))
  if (rows.length < 2) return null
  const fields: RecordField[] = fieldsOf(item).map((f) => (f.options ? { ...f, options: [...f.options] } : { ...f }))
  const body = rows.slice(1, MAX_RECORDS + 1)
  const columns = rows[0].map((header, c) => {
    const name = header.trim().slice(0, 100) || `Field ${c + 1}`
    const found = fields.find((f) => f.name.toLowerCase() === name.toLowerCase()) ?? (c === 0 ? fields[0] : undefined)
    if (found || fields.length >= MAX_FIELDS) return found
    const cells = body.map((r) => (r[c] ?? '').trim()).filter(Boolean)
    // Dates first: the number reader would take 31/12/2026 as 31122026.
    const type: FieldType = c > 0 && cells.length && cells.every((x) => readDate(x)) ? 'date' : c > 0 && cells.length && cells.every((x) => readNumber(x) !== null) ? 'number' : 'text'
    const field: RecordField = { id: newId(), name, type }
    fields.push(field)
    return field
  })
  const option = (field: RecordField, name: string): string | undefined => {
    const options = (field.options ??= [])
    const found = options.find((o) => o.name.toLowerCase() === name.toLowerCase())
    if (found) return found.id
    if (options.length >= MAX_OPTIONS) return undefined
    const created = { id: newId(), name: name.slice(0, 100), color: OPTION_COLORS[options.length % OPTION_COLORS.length] }
    options.push(created)
    return created.id
  }
  const records: RecordRow[] = body.map((row) => {
    const values: Record<string, unknown> = {}
    columns.forEach((field, c) => {
      const cell = (row[c] ?? '').trim()
      if (!field || !cell) return
      const value =
        field.type === 'text' ? cell.slice(0, 1000)
        : field.type === 'number' ? readNumber(cell) ?? undefined
        : field.type === 'date' ? readDate(cell) ?? undefined
        : field.type === 'checkbox' ? YES.has(cell.toLowerCase()) || undefined
        : field.type === 'select' ? option(field, cell)
        : [...new Set(cell.split(',').map((t) => t.trim()).filter(Boolean).map((t) => option(field, t)).filter(Boolean))]
      if (value !== undefined && !(Array.isArray(value) && !value.length)) values[field.id] = value
    })
    return { id: newId(), values }
  })
  // A select or tags field left with no options (pasted empty) keeps one, as the format asks.
  for (const f of fields) if ((f.type === 'select' || f.type === 'tags') && !f.options?.length) f.options = defaultOptions()
  return { ...item.data, fields, records }
}

// --- the item --------------------------------------------------------------------------------------------------

function draw(item: BoardItem, env: DrawEnv) {
  const p = paint(item, env)
  const { ctx } = env
  fillWith(item, env, 'white', { x: 0, y: 0, w: item.w, h: item.h })
  ctx.strokeStyle = p.faint
  ctx.lineWidth = 1 / env.zoom
  ctx.strokeRect(0, 0, item.w, item.h)
  const title = typeof item.data.title === 'string' ? item.data.title : ''
  label(p, title, PAD, TITLE_HEIGHT / 2, item.w - PAD * 2, { bold: true, size: Math.round(fontSizeOf(item.data.style)) })
  ctx.save()
  ctx.beginPath()
  ctx.rect(0, 0, item.w, item.h)
  ctx.clip()
  const view = viewOf(item)
  if (view === 'kanban') drawKanban(item, p)
  else if (view === 'timeline') drawTimeline(item, p)
  else if (view === 'matrix') drawMatrix(item, p)
  else drawTable(item, p)
  ctx.restore()
}

/** A new records item: a small task list that every view can show. */
function create(): ItemData {
  const day = Math.floor(Date.now() / DAY)
  const status: RecordField = {
    id: 'status',
    name: 'Status',
    type: 'select',
    options: [
      { id: 'todo', name: 'To do', color: 'gray' },
      { id: 'doing', name: 'Doing', color: 'blue' },
      { id: 'done', name: 'Done', color: 'green' },
    ],
  }
  const task = (name: string, s: string, from: number, to: number, effort: number, impact: number): RecordRow => ({
    id: newId(),
    values: { name, status: s, start: dateOf(day + from), end: dateOf(day + to), effort, impact },
  })
  return {
    title: '',
    view: 'table',
    fields: [
      { id: 'name', name: 'Name', type: 'text' },
      status,
      { id: 'start', name: 'Start', type: 'date' },
      { id: 'end', name: 'End', type: 'date' },
      { id: 'effort', name: 'Effort', type: 'number' },
      { id: 'impact', name: 'Impact', type: 'number' },
    ],
    records: [task('Task 1', 'done', 0, 2, 2, 8), task('Task 2', 'doing', 2, 6, 6, 7), task('Task 3', 'todo', 5, 9, 4, 3)],
  }
}

export const recordsType: ItemTypeDefinition = {
  type: 'records',
  defaultSize: { w: 640, h: 220 },
  create,
  draw,
  hitTest: (item, p, tolerance) => p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance,
  textBox: () => null,
  titles: (item) => [{ key: 'title', box: { x: 0, y: 0, w: item.w, h: TITLE_HEIGHT } }],
  titleText: (item) => (typeof item.data.title === 'string' ? item.data.title : ''),
  withTitle: (item, _key, title) => ({ ...item.data, title: title.replace(/\n/g, ' ').trim().slice(0, 200) }),
  styles: ['view', 'fontSize', 'font', 'details'],
  fixedRotation: true,
  autoHeight: true,
  fitHeight(item) {
    const view = viewOf(item)
    if (view === 'matrix') return Math.max(item.h, TITLE_HEIGHT + 260)
    if (view === 'kanban') return Math.ceil(kanbanHeight(item))
    if (view === 'timeline') return Math.ceil(timelineHeight(item))
    return TITLE_HEIGHT + rowHeight(item) * (recordsOf(item).length + 1) + 1
  },
  divider: {
    selectedOnly: true,
    at(item, p, tolerance) {
      const view = viewOf(item)
      if (view === 'kanban') return kanbanGroup(item) ? cardAt(item, p) : null
      if (view === 'timeline') return barAt(item, p, tolerance)
      if (view === 'matrix') return dotAt(item, p, tolerance)
      return null
    },
    cursor: (item, index) => (viewOf(item) === 'timeline' && index & 1 ? 'ew-resize' : 'grab'),
    move(item, index, p, start) {
      const view = viewOf(item)
      if (view === 'kanban') return moveCard(item, index, p)
      if (view === 'timeline') return moveBar(item, index, p, start)
      if (view === 'matrix') return moveDot(item, index, p)
      return item.data
    },
  },
  commands: {
    view: (item, value) => (RECORDS_VIEWS.includes(value as RecordsView) ? { ...item.data, view: value } : item.data),
  },
}

export const registerRecords = (): void => registerItemType(recordsType)
