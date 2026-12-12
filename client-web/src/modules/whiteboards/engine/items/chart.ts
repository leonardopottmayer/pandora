import type { BoardItem, ItemData } from '../model'
import { newId } from '../model'
import { registerItemType, type DrawEnv, type ItemTypeDefinition } from '../registry'
import { familyOf, fontSizeOf } from '../textLayout'
import { inkOn } from './drawText'

export type ChartKind = 'column' | 'bar' | 'line' | 'area' | 'pie' | 'donut'
export const CHART_KINDS: ChartKind[] = ['column', 'bar', 'line', 'area', 'pie', 'donut']

export interface Series {
  id: string
  name: string
  values: (number | null)[]
  color?: string
}

/** The colors series take in order when they have none of their own. */
export const SERIES_COLORS = ['blue', 'orange', 'green', 'purple', 'red', 'cyan', 'pink', 'yellow', 'lime', 'gray']
export const MAX_CATEGORIES = 50
export const MAX_SERIES = 10
const MIN_SCREEN_SIZE = 4

export const kindOf = (item: BoardItem): ChartKind => (CHART_KINDS.includes(item.data.kind as ChartKind) ? (item.data.kind as ChartKind) : 'column')
export const categoriesOf = (item: BoardItem): string[] => (Array.isArray(item.data.categories) ? item.data.categories.map((c) => String(c ?? '')) : [])
export const seriesOf = (item: BoardItem): Series[] => {
  const count = categoriesOf(item).length
  const list = Array.isArray(item.data.series) ? (item.data.series as Series[]) : []
  return list
    .filter((s) => s && typeof s.id === 'string')
    .map((s) => ({ ...s, values: Array.from({ length: count }, (_, i) => (typeof s.values?.[i] === 'number' && Number.isFinite(s.values[i]) ? s.values[i] : null)) }))
}
export const colorOf = (series: Series, index: number): string => series.color ?? SERIES_COLORS[index % SERIES_COLORS.length]

/** Round steps for an axis from `min` to `max`: about five, at 1, 2, 2.5 or 5 times a power of ten. */
export function ticks(min: number, max: number): number[] {
  if (min === max) max = min + 1
  const rough = (max - min) / 5
  const power = 10 ** Math.floor(Math.log10(rough))
  const step = [1, 2, 2.5, 5, 10].map((m) => m * power).find((s) => s >= rough)!
  const out: number[] = []
  for (let k = Math.floor(min / step); k <= Math.ceil(max / step); k++) out.push(Number((k * step).toPrecision(12)))
  return out
}

const format = (v: number) => new Intl.NumberFormat(undefined, { maximumFractionDigits: 2, notation: Math.abs(v) >= 10000 ? 'compact' : 'standard' }).format(v)

/** The lowest and highest the axis must show: each value, or each category's sums when stacked; always 0. */
function extent(series: Series[], count: number, stacked: boolean): [number, number] {
  let min = 0
  let max = 0
  for (let c = 0; c < count; c++) {
    let up = 0
    let down = 0
    for (const s of series) {
      const v = s.values[c]
      if (v === null) continue
      if (stacked) {
        if (v >= 0) up += v
        else down += v
      } else {
        max = Math.max(max, v)
        min = Math.min(min, v)
      }
    }
    max = Math.max(max, up)
    min = Math.min(min, down)
  }
  return [min, max]
}

function draw(item: BoardItem, env: DrawEnv) {
  const { ctx, host } = env
  const fs = fontSizeOf(item.data.style)
  const text = Math.round(fs * 0.72)
  const family = familyOf(item.data.style, host.fontFamily)
  const ink = inkOn(host.color, 'canvas')
  const faint = host.color('gray')
  const readable = !env.lod && text * env.zoom >= MIN_SCREEN_SIZE
  const kind = kindOf(item)
  const categories = categoriesOf(item)
  const series = seriesOf(item)
  const stacked = item.data.stacked === true && (kind === 'column' || kind === 'bar' || kind === 'area')
  const pie = kind === 'pie' || kind === 'donut'
  const font = (weight = 400) => `${weight} ${text}px ${family}`
  const pad = Math.round(fs * 0.6)
  ctx.save()
  ctx.textBaseline = 'middle'
  ctx.lineWidth = Math.max(1, 1 / Math.max(env.zoom, 0.5))

  let top = pad
  const title = typeof item.data.title === 'string' ? item.data.title : ''
  if (title) {
    if (readable) {
      ctx.fillStyle = ink
      ctx.textAlign = 'center'
      ctx.font = `700 ${Math.round(fs * 0.85)}px ${family}`
      ctx.fillText(title, item.w / 2, top + fs * 0.5, item.w - pad * 2)
    }
    top += Math.round(fs * 1.4)
  }

  // The legend along the bottom: the series, or a pie's slices.
  const entries = pie ? categories.map((name, i) => ({ name, color: SERIES_COLORS[i % SERIES_COLORS.length] })) : series.map((s, i) => ({ name: s.name, color: colorOf(s, i) }))
  let bottom = item.h - pad
  if (item.data.legend !== false && entries.length && (pie || series.length > 1)) {
    ctx.font = font()
    const swatch = text * 0.8
    const widths = entries.map((e) => swatch + 6 + env.measure(e.name, ctx.font) + 14)
    const rows: { start: number; width: number }[] = []
    widths.forEach((w, i) => {
      const row = rows[rows.length - 1]
      if (row && row.width + w <= item.w - pad * 2) row.width += w
      else rows.push({ start: i, width: w })
    })
    const lineH = text * 1.5
    bottom -= rows.length * lineH
    rows.forEach((row, r) => {
      const end = rows[r + 1]?.start ?? entries.length
      let x = (item.w - row.width) / 2
      const y = bottom + lineH * (r + 0.5) + pad / 2
      for (let i = row.start; i < end; i++) {
        ctx.fillStyle = host.color(entries[i].color)
        ctx.fillRect(x, y - swatch / 2, swatch, swatch)
        if (readable) {
          ctx.fillStyle = ink
          ctx.textAlign = 'left'
          ctx.fillText(entries[i].name, x + swatch + 6, y)
        }
        x += widths[i]
      }
    })
  }

  const labels = item.data.labels === true && readable
  if (pie) drawPie(item, env, { top, bottom, pad, text, ink, labels, font: font() })
  else drawAxes(item, env, { kind, stacked, top, bottom, pad, text, ink, faint, readable, labels, font: font() })
  ctx.restore()
}

interface Area {
  top: number
  bottom: number
  pad: number
  text: number
  ink: string
  labels: boolean
  font: string
}

function drawPie(item: BoardItem, env: DrawEnv, a: Area) {
  const { ctx, host } = env
  const values = (seriesOf(item)[0]?.values ?? []).map((v) => (v !== null && v > 0 ? v : 0))
  const total = values.reduce((sum, v) => sum + v, 0)
  const r = Math.max(4, Math.min(item.w - a.pad * 2, a.bottom - a.top) / 2)
  const cx = item.w / 2
  const cy = (a.top + a.bottom) / 2
  const hole = kindOf(item) === 'donut' ? r * 0.55 : 0
  if (!total) {
    ctx.strokeStyle = host.color('gray')
    ctx.beginPath()
    ctx.arc(cx, cy, r, 0, Math.PI * 2)
    ctx.stroke()
    return
  }
  let angle = -Math.PI / 2
  values.forEach((v, i) => {
    if (!v) return
    const sweep = (v / total) * Math.PI * 2
    ctx.fillStyle = host.color(SERIES_COLORS[i % SERIES_COLORS.length])
    ctx.beginPath()
    ctx.moveTo(cx + Math.cos(angle) * hole, cy + Math.sin(angle) * hole)
    ctx.arc(cx, cy, r, angle, angle + sweep)
    if (hole) ctx.arc(cx, cy, hole, angle + sweep, angle, true)
    ctx.closePath()
    ctx.fill()
    ctx.strokeStyle = host.color('canvas')
    ctx.stroke()
    if (a.labels && sweep > 0.25) {
      const mid = angle + sweep / 2
      const at = hole ? (r + hole) / 2 : r * 0.62
      ctx.fillStyle = inkOn(host.color, SERIES_COLORS[i % SERIES_COLORS.length])
      ctx.textAlign = 'center'
      ctx.font = a.font
      ctx.fillText(format(v), cx + Math.cos(mid) * at, cy + Math.sin(mid) * at)
    }
    angle += sweep
  })
}

function drawAxes(item: BoardItem, env: DrawEnv, a: Area & { kind: ChartKind; stacked: boolean; faint: string; readable: boolean }) {
  const { ctx, host } = env
  const categories = categoriesOf(item)
  const series = seriesOf(item)
  const n = Math.max(1, categories.length)
  const steps = ticks(...extent(series, categories.length, a.stacked))
  const lo = steps[0]
  const hi = steps[steps.length - 1]
  const across = a.kind === 'bar'
  ctx.font = a.font

  // The plot box: room on the left for value or category names, below for the others.
  const valueWidth = Math.max(...steps.map((v) => env.measure(format(v), a.font))) + 8
  const categoryWidth = Math.min(item.w * 0.35, Math.max(0, ...categories.map((c) => env.measure(c, a.font))) + 10)
  const left = a.pad + (across ? categoryWidth : valueWidth)
  const right = item.w - a.pad
  const bottom = a.bottom - a.text * 1.6
  // Values written over the bars or points need a line of room above the highest one.
  const top = a.top + a.text * (a.labels ? 1.6 : 0.6)
  if (right - left < 10 || bottom - top < 10) return
  // Where a value sits, and where category c's band starts and how wide it is, along their axes.
  const valueAt = (v: number) => (across ? left + ((v - lo) / (hi - lo)) * (right - left) : bottom - ((v - lo) / (hi - lo)) * (bottom - top))
  const band = (across ? bottom - top : right - left) / n
  const bandAt = (c: number) => (across ? top : left) + c * band

  // Grid and value names.
  ctx.strokeStyle = a.faint
  ctx.globalAlpha = 0.35
  for (const v of steps) {
    const p = valueAt(v)
    ctx.beginPath()
    if (across) {
      ctx.moveTo(p, top)
      ctx.lineTo(p, bottom)
    } else {
      ctx.moveTo(left, p)
      ctx.lineTo(right, p)
    }
    ctx.stroke()
  }
  ctx.globalAlpha = 1
  const zero = valueAt(Math.max(lo, Math.min(hi, 0)))
  ctx.strokeStyle = a.faint
  ctx.beginPath()
  if (across) {
    ctx.moveTo(zero, top)
    ctx.lineTo(zero, bottom)
  } else {
    ctx.moveTo(left, zero)
    ctx.lineTo(right, zero)
  }
  ctx.stroke()
  if (a.readable) {
    ctx.fillStyle = a.ink
    for (const v of steps) {
      if (across) {
        ctx.textAlign = 'center'
        ctx.fillText(format(v), valueAt(v), bottom + a.text * 0.9)
      } else {
        ctx.textAlign = 'right'
        ctx.fillText(format(v), left - 6, valueAt(v))
      }
    }
    categories.forEach((c, i) => {
      const mid = bandAt(i) + band / 2
      if (across) {
        ctx.textAlign = 'right'
        ctx.fillText(c, left - 6, mid, categoryWidth - 6)
      } else {
        ctx.textAlign = 'center'
        ctx.fillText(c, mid, bottom + a.text * 0.9, band - 4)
      }
    })
  }

  const label = (v: number, x: number, y: number) => {
    if (!a.labels) return
    ctx.fillStyle = a.ink
    ctx.textAlign = 'center'
    ctx.fillText(format(v), x, y)
  }

  if (a.kind === 'column' || a.kind === 'bar') {
    const inner = band * (a.stacked ? 0.6 : 0.75)
    const thick = a.stacked ? inner : inner / Math.max(1, series.length)
    for (let c = 0; c < categories.length; c++) {
      let up = 0
      let down = 0
      series.forEach((s, i) => {
        const v = s.values[c]
        if (v === null) return
        const from = a.stacked ? (v >= 0 ? up : down) : 0
        const to = from + v
        if (a.stacked) {
          if (v >= 0) up = to
          else down = to
        }
        const offset = bandAt(c) + (band - inner) / 2 + (a.stacked ? 0 : i * thick)
        const p0 = valueAt(from)
        const p1 = valueAt(to)
        ctx.fillStyle = host.color(colorOf(s, i))
        if (across) ctx.fillRect(Math.min(p0, p1), offset, Math.abs(p1 - p0), thick * 0.92)
        else ctx.fillRect(offset, Math.min(p0, p1), thick * 0.92, Math.abs(p1 - p0))
        // The value goes past the bar's end: right of or above it, left of or below it when negative.
        const half = env.measure(format(v), a.font) / 2 + 4
        if (across) label(v, v < 0 ? Math.min(p0, p1) - half : Math.max(p0, p1) + half, offset + thick / 2)
        else label(v, offset + thick * 0.46, v < 0 ? Math.max(p0, p1) + a.text * 0.7 : Math.min(p0, p1) - a.text * 0.7)
      })
    }
    return
  }

  // Lines and areas: a point per category in the middle of its band; a gap breaks the line.
  const base = new Array<number>(categories.length).fill(0)
  series.forEach((s, i) => {
    const color = host.color(colorOf(s, i))
    const points = s.values.map((v, c) => {
      if (v === null) return a.stacked ? { x: bandAt(c) + band / 2, from: base[c], to: base[c] } : null
      const from = a.stacked ? base[c] : 0
      return { x: bandAt(c) + band / 2, from, to: from + v }
    })
    if (a.stacked) points.forEach((p, c) => p && (base[c] = p.to))
    const runs: { x: number; from: number; to: number }[][] = [[]]
    for (const p of points) {
      if (p) runs[runs.length - 1].push(p)
      else if (runs[runs.length - 1].length) runs.push([])
    }
    for (const run of runs.filter((r) => r.length)) {
      if (a.kind === 'area') {
        ctx.fillStyle = color
        ctx.globalAlpha = 0.3
        ctx.beginPath()
        run.forEach((p, k) => (k ? ctx.lineTo(p.x, valueAt(p.to)) : ctx.moveTo(p.x, valueAt(p.to))))
        for (const p of [...run].reverse()) ctx.lineTo(p.x, valueAt(p.from))
        ctx.closePath()
        ctx.fill()
        ctx.globalAlpha = 1
      }
      ctx.strokeStyle = color
      ctx.lineWidth = Math.max(2, 2 / Math.max(env.zoom, 0.5))
      ctx.beginPath()
      run.forEach((p, k) => (k ? ctx.lineTo(p.x, valueAt(p.to)) : ctx.moveTo(p.x, valueAt(p.to))))
      ctx.stroke()
      ctx.fillStyle = color
      for (const p of run) {
        ctx.beginPath()
        ctx.arc(p.x, valueAt(p.to), Math.max(2.5, a.text * 0.22), 0, Math.PI * 2)
        ctx.fill()
      }
    }
    s.values.forEach((v, c) => v !== null && points[c] && label(v, points[c]!.x, valueAt(points[c]!.to) - a.text * 0.8))
  })
}

/** The chart with a new series at the end, every value empty, and its id. */
export function addSeries(item: BoardItem): ItemData | null {
  const series = seriesOf(item)
  if (series.length >= MAX_SERIES) return null
  const s: Series = { id: newId(), name: `Series ${series.length + 1}`, values: categoriesOf(item).map(() => null) }
  return { ...item.data, series: [...series, s] }
}

/** The chart with one more category at the end, its values empty. */
export function addCategory(item: BoardItem): ItemData | null {
  const categories = categoriesOf(item)
  if (categories.length >= MAX_CATEGORIES) return null
  return { ...item.data, categories: [...categories, `Category ${categories.length + 1}`], series: seriesOf(item).map((s) => ({ ...s, values: [...s.values, null] })) }
}

/**
 * A typed or pasted number: "1.234,5" (pt-BR) and "1,234.5" (en) both read as 1234.5, and a lone separator before
 * groups of three digits ("1.500", "2,000,000") is a thousands one. Anything else is a gap.
 */
export function readNumber(cell?: string): number | null {
  let clean = (cell ?? '').trim().replace(/[^\d,.-]/g, '')
  if (/^-?[1-9]\d{0,2}([.,])\d{3}(\1\d{3})*$/.test(clean)) clean = clean.replace(/[.,]/g, '')
  else clean = clean.lastIndexOf(',') > clean.lastIndexOf('.') ? clean.replace(/\./g, '').replace(',', '.') : clean.replace(/,/g, '')
  const v = Number(clean)
  return clean && Number.isFinite(v) ? v : null
}

/**
 * Data pasted from a spreadsheet, tab-separated: the first row names the series (its first cell is ignored), each
 * row after it is a category and its values. Null when it is not a table of at least one category and one series.
 */
export function pastedTable(item: BoardItem, text: string): ItemData | null {
  const rows = text.replace(/\r/g, '').split('\n').filter((r) => r.trim()).map((r) => r.split('\t'))
  if (rows.length < 2 || rows[0].length < 2) return null
  const names = rows[0].slice(1, MAX_SERIES + 1)
  const body = rows.slice(1, MAX_CATEGORIES + 1)
  const old = seriesOf(item)
  return {
    ...item.data,
    categories: body.map((r) => r[0].trim().slice(0, 100)),
    series: names.map((name, i) => ({ ...old[i], id: old[i]?.id ?? newId(), name: name.trim().slice(0, 100), values: body.map((r) => readNumber(r[i + 1])) })),
  }
}

/** A chart drawn from its own numbers: columns, bars, lines, areas, a pie or a donut. The title is edited in place. */
export const chartType: ItemTypeDefinition = {
  type: 'chart',
  defaultSize: { w: 480, h: 300 },
  create: () => ({
    kind: 'column',
    title: '',
    categories: ['Q1', 'Q2', 'Q3', 'Q4'],
    series: [{ id: newId(), name: 'Series 1', values: [12, 18, 15, 22] }],
    legend: true,
  }),
  draw,
  hitTest: (item, p, tolerance) => p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance,
  textBox: () => null,
  titles: (item) => [{ key: 'title', box: { x: 0, y: 0, w: item.w, h: Math.round(fontSizeOf(item.data.style) * 2) } }],
  titleText: (item) => (typeof item.data.title === 'string' ? item.data.title : ''),
  withTitle: (item, _key, title) => ({ ...item.data, title: title.replace(/\n/g, ' ').trim().slice(0, 200) || undefined }),
  styles: ['kind', 'fontSize', 'font', 'details'],
  fixedRotation: true,
  commands: {
    kind: (item, value) => (CHART_KINDS.includes(value as ChartKind) ? { ...item.data, kind: value } : item.data),
  },
}

export const registerChart = (): void => registerItemType(chartType)
