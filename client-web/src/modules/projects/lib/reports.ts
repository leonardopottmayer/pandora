import dayjs from 'dayjs'
import { csvCell } from './queries'
import type {
  BurndownDto,
  DashboardWidget,
  FlowDto,
  QueryChartPointDto,
  RoadmapItemDto,
  TrendDto,
  VelocityDto,
  WidgetConfig,
  WidgetKind,
} from '../models'

/** What a report shows: the same shape a dashboard widget keeps, so the Reports page and a widget draw alike. */
export interface ReportSpec {
  kind: WidgetKind
  config: WidgetConfig
}

export const REPORT_KINDS: WidgetKind[] = [
  'burndown',
  'burnup',
  'velocity',
  'cumulative-flow',
  'lead-cycle',
  'trend',
  'query-chart',
  'query-count',
  'query-list',
]

/** The kinds that read a saved query, and must have one. */
export const NEEDS_QUERY: WidgetKind[] = ['query-chart', 'query-count', 'query-list']

/** The defaults a new report or widget starts with. */
export function defaultConfig(kind: WidgetKind): WidgetConfig {
  switch (kind) {
    case 'burndown':
    case 'burnup':
      return { current: true, metric: 'points' }
    case 'velocity':
      return { count: 6, metric: 'points' }
    case 'cumulative-flow':
      return { days: 30 }
    case 'lead-cycle':
      return { days: 90 }
    case 'trend':
      return { weeks: 12 }
    case 'query-chart':
      return { chart: 'bar', groupBy: 'state', aggregate: 'count' }
    case 'query-list':
      return { limit: 10 }
    default:
      return {}
  }
}

/** A spec still missing what its kind needs (a saved query, a sprint), so it cannot run yet. */
export function isIncomplete(spec: ReportSpec): boolean {
  const c = spec.config
  if (NEEDS_QUERY.includes(spec.kind) && !c.savedQueryId) return true
  if ((spec.kind === 'burndown' || spec.kind === 'burnup') && !c.current && !c.iterationId && !c.releaseId) return true
  return spec.kind === 'query-chart' && c.chart !== 'trend' && !c.groupBy
}

/** The start of a window of `count` units ending today, as the API takes it. */
const since = (today: string, count: number, unitDays = 1) =>
  dayjs(today).subtract(count * unitDays - 1, 'day').format('YYYY-MM-DD')

/**
 * The request a report needs: a GET with its query string, or a POST with a body (query charts). The saved query
 * of the list and count widgets runs through the query endpoint (`run`).
 */
export type ReportRequest =
  | { method: 'get'; path: string; params: Record<string, string | number | boolean> }
  | { method: 'post'; path: string; body: Record<string, unknown> }
  | { method: 'run'; savedQueryId: string }

export function reportRequest(spec: ReportSpec, today: string): ReportRequest {
  const c = spec.config
  const params: Record<string, string | number | boolean> = {}
  const set = (name: string, value: string | number | boolean | null | undefined) => {
    if (value !== null && value !== undefined && value !== '') params[name] = value
  }
  switch (spec.kind) {
    case 'burndown':
    case 'burnup':
      if (c.current) set('current', true)
      else {
        set('iterationId', c.iterationId)
        set('releaseId', c.releaseId)
      }
      set('metric', c.metric)
      return { method: 'get', path: 'reports/burndown', params }
    case 'velocity':
      set('count', c.count)
      set('metric', c.metric)
      return { method: 'get', path: 'reports/velocity', params }
    case 'cumulative-flow':
    case 'lead-cycle':
      set('from', since(today, c.days ?? (spec.kind === 'lead-cycle' ? 90 : 30)))
      set('to', today)
      set('levelId', c.levelId)
      set('savedQueryId', c.savedQueryId)
      return { method: 'get', path: spec.kind === 'lead-cycle' ? 'reports/lead-cycle' : 'reports/cumulative-flow', params }
    case 'trend':
      set('from', since(today, c.weeks ?? 12, 7))
      set('to', today)
      set('savedQueryId', c.savedQueryId)
      return { method: 'get', path: 'reports/trend', params }
    case 'query-chart':
      return {
        method: 'post',
        path: 'reports/query-chart',
        body: {
          savedQueryId: c.savedQueryId,
          chart: c.chart ?? 'bar',
          groupBy: c.groupBy ?? null,
          splitBy: c.chart === 'stacked-bar' || c.chart === 'pivot' ? (c.splitBy ?? null) : null,
          aggregate: c.aggregate ?? 'count',
          ...(c.days ? { from: since(today, c.days), to: today } : {}),
        },
      }
    default:
      return { method: 'run', savedQueryId: c.savedQueryId ?? '' }
  }
}

/** A long-format row for the chart library: one point of one series. */
export interface SeriesPoint {
  x: string
  series: string
  value: number
}

/** Burndown: remaining and the ideal line. Burnup: completed and scope. Days after today carry only the ideal. */
export function burndownSeries(data: BurndownDto, up: boolean, labels: Record<string, string>): SeriesPoint[] {
  return data.days.flatMap((d) => {
    const x = dayjs(d.day).format('DD/MM')
    const points: SeriesPoint[] = []
    const push = (series: string, value: number | null) => value !== null && points.push({ x, series: labels[series], value })
    if (up) {
      push('completed', d.completed)
      push('scope', d.scope)
    } else {
      push('remaining', d.remaining)
      push('ideal', d.ideal)
    }
    return points
  })
}

export function velocitySeries(data: VelocityDto, labels: Record<string, string>): SeriesPoint[] {
  return data.sprints.flatMap((s) => [
    { x: s.name, series: labels.committed, value: s.committed },
    { x: s.name, series: labels.completed, value: s.completed },
  ])
}

export const FLOW_CATEGORIES = ['proposed', 'inProgress', 'resolved', 'completed'] as const

/** Stacked from the bottom: completed first, so the finished work grows from the base. */
export function flowSeries(data: FlowDto, labels: Record<string, string>): SeriesPoint[] {
  return data.days.flatMap((d) =>
    [...FLOW_CATEGORIES].reverse().map((c) => ({ x: dayjs(d.day).format('DD/MM'), series: labels[c], value: d[c] })),
  )
}

export function trendSeries(data: TrendDto, labels: Record<string, string>): SeriesPoint[] {
  return data.weeks.flatMap((w) => {
    const x = dayjs(w.weekStart).format('DD/MM')
    return [
      { x, series: labels.opened, value: w.opened },
      { x, series: labels.closed, value: w.closed },
      { x, series: labels.open, value: w.open },
    ]
  })
}

/** A pivot of a query chart: the groups as rows, the splits as columns, a total per row. */
export function pivotTable(series: QueryChartPointDto[], empty: string) {
  const name = (v: string | null) => v ?? empty
  const splits = [...new Set(series.map((p) => name(p.split)))].sort()
  const rows = new Map<string, Record<string, number>>()
  for (const p of series) {
    const row = rows.get(name(p.group)) ?? {}
    row[name(p.split)] = (row[name(p.split)] ?? 0) + p.value
    rows.set(name(p.group), row)
  }
  return {
    splits,
    rows: [...rows.entries()]
      .map(([group, values]) => ({ group, values, total: Object.values(values).reduce((a, b) => a + b, 0) }))
      .sort((a, b) => b.total - a.total || a.group.localeCompare(b.group)),
  }
}

// The dashboard grid: 12 columns, rows of fixed height.

export const GRID_COLUMNS = 12
export const MAX_HEIGHT = 8

/** Where a new widget goes: under everything, at the left. */
export function placeNew(widgets: DashboardWidget[], w: number, h: number): Pick<DashboardWidget, 'x' | 'y' | 'w' | 'h'> {
  const bottom = widgets.reduce((max, widget) => Math.max(max, widget.y + widget.h), 0)
  return { x: 0, y: bottom, w: Math.min(w, GRID_COLUMNS), h }
}

export type Direction = 'left' | 'right' | 'up' | 'down'

/** Moves one widget a step, kept on the grid. */
export function moveWidget(widgets: DashboardWidget[], index: number, direction: Direction): DashboardWidget[] {
  return widgets.map((w, i) => {
    if (i !== index) return w
    const dx = direction === 'left' ? -1 : direction === 'right' ? 1 : 0
    const dy = direction === 'up' ? -1 : direction === 'down' ? 1 : 0
    return { ...w, x: Math.min(Math.max(0, w.x + dx), GRID_COLUMNS - w.w), y: Math.max(0, w.y + dy) }
  })
}

/** Grows or shrinks one widget, kept on the grid (it moves left when it would pass the last column). */
export function resizeWidget(widgets: DashboardWidget[], index: number, dw: number, dh: number): DashboardWidget[] {
  return widgets.map((w, i) => {
    if (i !== index) return w
    const width = Math.min(Math.max(1, w.w + dw), GRID_COLUMNS)
    return { ...w, w: width, x: Math.min(w.x, GRID_COLUMNS - width), h: Math.min(Math.max(1, w.h + dh), MAX_HEIGHT) }
  })
}

// The roadmap timeline.

export type RoadmapZoom = 'month' | 'quarter'

/** Pixels per day for each zoom. */
export const DAY_WIDTH: Record<RoadmapZoom, number> = { month: 8, quarter: 3 }

export interface RoadmapScale {
  start: string
  end: string
  dayWidth: number
  width: number
}

/** From the first month any date touches to the end of the last one (today always in), at the zoom's width. */
export function roadmapScale(dates: (string | null)[], today: string, zoom: RoadmapZoom): RoadmapScale {
  const all = [today, ...dates.filter((d): d is string => !!d)].sort()
  const start = dayjs(all[0]).startOf('month')
  const end = dayjs(all[all.length - 1]).endOf('month').add(1, 'month')
  const days = end.diff(start, 'day') + 1
  return { start: start.format('YYYY-MM-DD'), end: end.format('YYYY-MM-DD'), dayWidth: DAY_WIDTH[zoom], width: days * DAY_WIDTH[zoom] }
}

/** A date's left position on the timeline, in pixels. */
export const xOf = (date: string, scale: RoadmapScale) => dayjs(date).diff(dayjs(scale.start), 'day') * scale.dayWidth

/** An item's bar: from its start to the end of its end day; one date only is a point. Null without dates. */
export function barOf(item: Pick<RoadmapItemDto, 'startDate' | 'endDate'>, scale: RoadmapScale) {
  const from = item.startDate ?? item.endDate
  const to = item.endDate ?? item.startDate
  if (!from || !to) return null
  const left = xOf(from < to ? from : to, scale)
  const right = xOf(from < to ? to : from, scale) + scale.dayWidth
  return { left, width: right - left, point: !item.startDate || !item.endDate }
}

/** The month labels across the timeline. */
export function monthsOf(scale: RoadmapScale): { label: string; left: number; width: number }[] {
  const months = []
  for (let m = dayjs(scale.start); !m.isAfter(dayjs(scale.end)); m = m.add(1, 'month')) {
    const left = xOf(m.format('YYYY-MM-DD'), scale)
    months.push({ label: m.format('MM/YYYY'), left, width: m.daysInMonth() * scale.dayWidth })
  }
  return months
}

/** The report in the Reports page's URL, and back. */
export function specToParams(spec: ReportSpec): Record<string, string> {
  const params: Record<string, string> = { report: spec.kind }
  for (const [name, value] of Object.entries(spec.config)) if (value !== null && value !== undefined && value !== '') params[name] = String(value)
  return params
}

const NUMBERS = ['count', 'days', 'weeks', 'limit']

export function specFromParams(params: URLSearchParams): ReportSpec {
  const kind = REPORT_KINDS.find((k) => k === params.get('report')) ?? 'burndown'
  if (!params.has('report')) return { kind, config: defaultConfig(kind) }
  const config: Record<string, unknown> = {}
  params.forEach((value, name) => {
    if (name === 'report' || name === 'item') return
    config[name] = NUMBERS.includes(name) ? Number(value) : name === 'current' ? value === 'true' : value
  })
  return { kind, config: config as WidgetConfig }
}

/** A report's numbers as CSV: the rows of its main list (days, sprints, weeks, items or points), one column per number or text. */
export function reportCsv(data: unknown): string {
  const d = (data ?? {}) as Record<string, unknown>
  const flow = d.flow as Record<string, unknown> | null | undefined
  const list = (flow ? flow.days : ['days', 'sprints', 'weeks', 'items', 'series'].map((k) => d[k]).find(Array.isArray)) as
    | Record<string, unknown>[]
    | undefined
  if (!list?.length) return ''
  const columns = Object.keys(list[0]).filter((k) => list.some((r) => r[k] === null || typeof r[k] !== 'object'))
  return [columns.map(csvCell), ...list.map((r) => columns.map((c) => csvCell(r[c])))].map((l) => l.join(',')).join('\r\n')
}
