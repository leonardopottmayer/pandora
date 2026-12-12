import { describe, expect, it } from 'vitest'
import type { BoardItem } from '../model'
import { addCategory, categoriesOf, pastedTable, readNumber, seriesOf, ticks } from './chart'

const chart = (data: object): BoardItem => ({ id: 'c', type: 'chart', x: 0, y: 0, w: 480, h: 300, rotation: 0, z: 1, data }) as BoardItem

describe('chart', () => {
  it('picks round axis steps that cover the values', () => {
    expect(ticks(0, 22)).toEqual([0, 5, 10, 15, 20, 25])
    expect(ticks(-3, 4.5)).toEqual([-4, -2, 0, 2, 4, 6])
    expect(ticks(0, 0)).toEqual([0, 0.2, 0.4, 0.6, 0.8, 1])
  })

  it('reads numbers written either way', () => {
    expect(readNumber('1.234,5')).toBe(1234.5)
    expect(readNumber('1,234.5')).toBe(1234.5)
    expect(readNumber('R$ 12')).toBe(12)
    expect(readNumber('1.500')).toBe(1500)
    expect(readNumber('2,000,000')).toBe(2000000)
    expect(readNumber('12,5')).toBe(12.5)
    expect(readNumber('0.125')).toBe(0.125)
    expect(readNumber('')).toBeNull()
    expect(readNumber('n/a')).toBeNull()
  })

  it('fills categories and series from pasted spreadsheet rows, keeping series ids', () => {
    const item = chart({ kind: 'line', categories: ['x'], series: [{ id: 'keep', name: 'Old', values: [1], color: 'red' }] })
    const data = pastedTable(item, 'Month\tSales\tCosts\r\nJan\t10\t4\nFeb\t12,5\t\n')!
    expect(data.categories).toEqual(['Jan', 'Feb'])
    expect(data.series).toEqual([
      { id: 'keep', name: 'Sales', values: [10, 12.5], color: 'red' },
      { id: expect.any(String), name: 'Costs', values: [4, null] },
    ])
    expect(pastedTable(item, 'just text')).toBeNull()
  })

  it('pads and trims series values to the categories', () => {
    const item = chart({ categories: ['a', 'b'], series: [{ id: 's', name: 'S', values: [1, 'x', 3] }] })
    expect(seriesOf(item)[0].values).toEqual([1, null])
    const more = chart(addCategory(item)!)
    expect(categoriesOf(more)).toEqual(['a', 'b', 'Category 3'])
    expect(seriesOf(more)[0].values).toEqual([1, null, null])
  })
})
