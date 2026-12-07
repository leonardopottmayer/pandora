import { describe, expect, it } from 'vitest'
import type { BurndownDto, DashboardWidget } from '../models'
import {
  barOf,
  burndownSeries,
  isIncomplete,
  moveWidget,
  pivotTable,
  placeNew,
  reportCsv,
  reportRequest,
  resizeWidget,
  roadmapScale,
  specFromParams,
  specToParams,
} from './reports'

const widget = (x: number, y: number, w: number, h: number): DashboardWidget => ({ id: '', kind: 'velocity', title: null, x, y, w, h, config: {} })

describe('reportRequest', () => {
  it('asks for the current sprint, or the chosen one', () => {
    expect(reportRequest({ kind: 'burndown', config: { current: true, metric: 'points' } }, '2026-12-07')).toEqual({
      method: 'get', path: 'reports/burndown', params: { current: true, metric: 'points' },
    })
    expect(reportRequest({ kind: 'burnup', config: { iterationId: 'S1', metric: 'hours' } }, '2026-12-07')).toEqual({
      method: 'get', path: 'reports/burndown', params: { iterationId: 'S1', metric: 'hours' },
    })
  })

  it('ends windows today and counts today in', () => {
    const r = reportRequest({ kind: 'cumulative-flow', config: { days: 30 } }, '2026-12-07')
    expect(r).toEqual({ method: 'get', path: 'reports/cumulative-flow', params: { from: '2026-11-08', to: '2026-12-07' } })
    const trend = reportRequest({ kind: 'trend', config: { weeks: 2 } }, '2026-12-07')
    expect(trend.method === 'get' && trend.params.from).toBe('2026-11-24')
  })

  it('posts a query chart, dropping the split unless the chart stacks or pivots', () => {
    const r = reportRequest({ kind: 'query-chart', config: { savedQueryId: 'q', chart: 'bar', groupBy: 'state', splitBy: 'type' } }, '2026-12-07')
    expect(r).toEqual({ method: 'post', path: 'reports/query-chart', body: { savedQueryId: 'q', chart: 'bar', groupBy: 'state', splitBy: null, aggregate: 'count' } })
  })

  it('runs the saved query for a list or count', () => {
    expect(reportRequest({ kind: 'query-count', config: { savedQueryId: 'q' } }, '2026-12-07')).toEqual({ method: 'run', savedQueryId: 'q' })
  })
})

describe('isIncomplete', () => {
  it('needs a query, a sprint and a group as its kind asks', () => {
    expect(isIncomplete({ kind: 'query-list', config: {} })).toBe(true)
    expect(isIncomplete({ kind: 'burndown', config: { metric: 'points' } })).toBe(true)
    expect(isIncomplete({ kind: 'query-chart', config: { savedQueryId: 'q', chart: 'pie' } })).toBe(true)
    expect(isIncomplete({ kind: 'query-chart', config: { savedQueryId: 'q', chart: 'trend' } })).toBe(false)
    expect(isIncomplete({ kind: 'velocity', config: {} })).toBe(false)
  })
})

describe('series', () => {
  it('leaves the future days of a burndown with the ideal line only', () => {
    const data = { days: [{ day: '2026-12-01', scope: 10, completed: 2, remaining: 8, ideal: 10 }, { day: '2026-12-02', scope: null, completed: null, remaining: null, ideal: 5 }] } as unknown as BurndownDto
    const labels = { remaining: 'R', ideal: 'I' }
    expect(burndownSeries(data, false, labels)).toEqual([
      { x: '01/12', series: 'R', value: 8 },
      { x: '01/12', series: 'I', value: 10 },
      { x: '02/12', series: 'I', value: 5 },
    ])
  })

  it('pivots groups into rows and splits into columns, biggest first', () => {
    const pivot = pivotTable([
      { group: 'Active', split: 'Bug', value: 2 },
      { group: 'Active', split: null, value: 1 },
      { group: 'New', split: 'Bug', value: 5 },
    ], '-')
    expect(pivot.splits).toEqual(['-', 'Bug'])
    expect(pivot.rows).toEqual([
      { group: 'New', values: { Bug: 5 }, total: 5 },
      { group: 'Active', values: { Bug: 2, '-': 1 }, total: 3 },
    ])
  })

  it('exports the main list as CSV, skipping nested values', () => {
    expect(reportCsv({ sprints: [{ name: 'S1, a', committed: 5, completed: 3 }], average: 3 })).toBe('name,committed,completed\r\n"S1, a",5,3')
    expect(reportCsv({ chart: 'trend', series: [], flow: { days: [{ day: '2026-12-01', proposed: 1 }] } })).toBe('day,proposed\r\n2026-12-01,1')
    expect(reportCsv(undefined)).toBe('')
  })
})

describe('grid', () => {
  it('places a new widget under everything', () => {
    expect(placeNew([widget(0, 0, 6, 4), widget(6, 2, 6, 3)], 6, 4)).toEqual({ x: 0, y: 5, w: 6, h: 4 })
  })

  it('keeps moves and sizes on the grid', () => {
    const list = [widget(10, 0, 2, 1)]
    expect(moveWidget(list, 0, 'right')[0].x).toBe(10)
    expect(moveWidget(list, 0, 'up')[0].y).toBe(0)
    const wider = resizeWidget(list, 0, 1, 0)[0]
    expect([wider.x, wider.w]).toEqual([9, 3])
    expect(resizeWidget([widget(0, 0, 1, 8)], 0, -1, 1)[0]).toMatchObject({ w: 1, h: 8 })
  })
})

describe('roadmap', () => {
  it('spans whole months around the dates and today', () => {
    const scale = roadmapScale(['2026-12-20', null], '2026-11-15', 'month')
    expect(scale.start).toBe('2026-11-01')
    expect(scale.end).toBe('2027-01-31')
    expect(scale.width).toBe(92 * 8)
  })

  it('draws a bar to the end of its last day, a point for one date, nothing without dates', () => {
    const scale = roadmapScale([], '2026-12-07', 'month')
    expect(barOf({ startDate: '2026-12-02', endDate: '2026-12-03' }, scale)).toEqual({ left: 8, width: 16, point: false })
    expect(barOf({ startDate: null, endDate: '2026-12-03' }, scale)).toEqual({ left: 16, width: 8, point: true })
    expect(barOf({ startDate: null, endDate: null }, scale)).toBeNull()
  })
})

describe('URL', () => {
  it('round-trips a spec through the query string', () => {
    const spec = { kind: 'velocity' as const, config: { count: 4, metric: 'hours' as const } }
    expect(specFromParams(new URLSearchParams(specToParams(spec)))).toEqual(spec)
    expect(specFromParams(new URLSearchParams('report=burndown&current=true&item=PAN-1'))).toEqual({ kind: 'burndown', config: { current: true } })
    expect(specFromParams(new URLSearchParams())).toEqual({ kind: 'burndown', config: { current: true, metric: 'points' } })
  })
})
