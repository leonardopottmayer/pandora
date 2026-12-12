import { describe, expect, it } from 'vitest'
import type { BoardItem } from '../model'
import { readNumber } from './chart'
import { dayOf, moveBar, moveCard, moveDot, pastedRecords, readDate, recordsType, withField, type RecordRow } from './records'

const item = (data: Record<string, unknown>, w = 600, h = 400): BoardItem =>
  ({ id: 'r', type: 'records', x: 0, y: 0, w, h, rotation: 0, z: 1, data }) as BoardItem

const fields = [
  { id: 'name', name: 'Task', type: 'text' },
  { id: 'status', name: 'Status', type: 'select', options: [{ id: 'todo', name: 'To do' }, { id: 'done', name: 'Done' }] },
  { id: 'start', name: 'Start', type: 'date' },
  { id: 'end', name: 'End', type: 'date' },
  { id: 'x', name: 'Effort', type: 'number' },
  { id: 'y', name: 'Impact', type: 'number' },
]
const records: RecordRow[] = [
  { id: 'a', values: { name: 'A', status: 'todo', start: '2026-12-01', end: '2026-12-03', x: 2, y: 8 } },
  { id: 'b', values: { name: 'B', status: 'todo', start: '2026-12-02' } },
  { id: 'c', values: { name: 'C', status: 'done', start: '2026-12-05', end: '2026-12-10' } },
]
const records_ = (data: Record<string, unknown>) => data.records as RecordRow[]

describe('records', () => {
  it('moves a card to the column under the point, as its first card', () => {
    const board = item({ view: 'kanban', fields, records })
    // Two columns, each about 290 wide: x 450 is the second ("Done"); y at the top of the column.
    const data = moveCard(board, 0, { x: 450, y: 60 })
    expect(records_(data).map((r) => [r.id, r.values.status])).toEqual([['b', 'todo'], ['a', 'done'], ['c', 'done']])
  })

  it('moves a bar by whole days and stretches its end, never before its start', () => {
    const board = item({ view: 'timeline', fields, records, timeline: { scale: 'day' } })
    const start = { x: 300, y: 0 }
    const perDay = (() => {
      const moved = moveBar(board, 0, { x: 400, y: 0 }, start)
      return 100 / (dayOf(records_(moved)[0].values.start)! - dayOf('2026-12-01')!)
    })()
    const moved = moveBar(board, 0, { x: 300 + perDay * 2, y: 0 }, start)
    expect(records_(moved)[0].values).toMatchObject({ start: '2026-12-03', end: '2026-12-05' })
    const shrunk = moveBar(board, 1, { x: 300 - perDay * 10, y: 0 }, start)
    expect(records_(shrunk)[0].values).toMatchObject({ start: '2026-12-01', end: '2026-12-01' })
  })

  it('places a point from where it is dropped, on the matrix scale', () => {
    const board = item({ view: 'matrix', fields, records, matrix: { max: 10 } })
    const data = moveDot(board, 1, { x: 30 + (600 - 24 - 18) / 2, y: 40 })
    expect(records_(data)[1].values).toMatchObject({ x: 5, y: 10 })
  })

  it('reads pasted rows into fields: known names, new typed fields and new options', () => {
    const board = item({ view: 'table', fields, records })
    const data = pastedRecords(board, 'Task\tStatus\tCost\tDue\nShip\tDone\t1.234,5\t31/12/2026\nPlan\tBlocked\t\t\n', readNumber)!
    const made = data.fields as typeof fields
    expect(made.map((f) => [f.name, f.type])).toContainEqual(['Cost', 'number'])
    expect(made.map((f) => [f.name, f.type])).toContainEqual(['Due', 'date'])
    const status = made.find((f) => f.id === 'status')!
    expect(status.options!.map((o) => o.name)).toEqual(['To do', 'Done', 'Blocked'])
    const cost = made.find((f) => f.name === 'Cost')!.id
    expect(records_(data)[0].values).toMatchObject({ name: 'Ship', status: 'done', [cost]: 1234.5 })
    expect(readDate('2026-02-30')).toBeNull()
  })

  it('drops a field’s values and view references when its type changes', () => {
    const board = item({ view: 'kanban', fields, records, kanban: { group: 'status' } })
    const data = withField(board, 'status', { type: 'text' })
    expect(records_(data).some((r) => 'status' in r.values)).toBe(false)
    expect(data.kanban).toEqual({})
  })

  it('grows with its rows as a table and keeps its box as a matrix', () => {
    const fit = {} as never
    expect(recordsType.fitHeight!(item({ view: 'table', fields, records }, 600, 10), fit)).toBeGreaterThan(100)
    expect(recordsType.fitHeight!(item({ view: 'matrix', fields, records }, 600, 500), fit)).toBe(500)
  })
})
