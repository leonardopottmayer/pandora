import { describe, expect, it } from 'vitest'
import type { BoardItem } from '../model'
import { cellsOf, columnsOf, gridType } from './grid'

const grid = (data: BoardItem['data']): BoardItem => ({ id: 'g', type: 'grid', x: 0, y: 0, w: 300, h: 100, rotation: 0, z: 1, data })

describe('grid commands', () => {
  it('adds and removes columns in every row, keeping the last one', () => {
    const g = grid({ columns: [1, 2], cells: [[{ fill: 'red' }, {}], [{}, {}]] })
    const wider = grid(gridType.commands!.addColumn(g, true))
    expect(columnsOf(wider)).toEqual([1, 2, 2])
    expect(cellsOf(wider).map((row) => row.length)).toEqual([3, 3])
    const one = grid(gridType.commands!.removeColumn(grid(gridType.commands!.removeColumn(g, true)), true))
    expect(columnsOf(one)).toEqual([1])
    expect(cellsOf(one)).toEqual([[{ fill: 'red' }], [{}]])
  })

  it('drops a cell text left empty but keeps its fill', () => {
    const g = grid({ columns: [1], cells: [[{ text: [{ type: 'paragraph', content: [{ text: 'a' }] }], fill: 'red' }]] })
    expect(JSON.parse(JSON.stringify(gridType.withSlotText!(g, '0:0', [])))).toEqual({ columns: [1], cells: [[{ fill: 'red' }]] })
  })
})
