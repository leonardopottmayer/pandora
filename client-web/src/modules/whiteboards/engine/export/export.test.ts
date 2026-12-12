import { describe, expect, it } from 'vitest'
import type { BoardItem } from '../model'
import { presentOrder } from '../present'
import { exportRegion } from './export'
import { writePdf } from './pdf'

const frame = (id: string, x: number, y: number, order?: number): BoardItem => ({
  id, type: 'frame', x, y, w: 100, h: 100, rotation: 0, z: 1, data: order === undefined ? {} : { order },
})

describe('export', () => {
  it('adds the margin around the boxes', () => {
    expect(exportRegion([{ x: 0, y: 0, w: 100, h: 50 }, { x: 200, y: 100, w: 10, h: 10 }])).toEqual({ x: -40, y: -40, w: 290, h: 190 })
    expect(exportRegion([])).toBeNull()
  })

  it('presents numbered frames first, then the rest by rows', () => {
    const order = presentOrder([frame('c', 300, 0), frame('b', 0, 0), frame('d', 0, 200), frame('a', 500, 500, 1)])
    expect(order.map((f) => f.id)).toEqual(['a', 'b', 'c', 'd'])
  })

  it('writes a PDF with one page per picture', () => {
    const pdf = new TextDecoder('latin1').decode(writePdf([{ jpeg: new Uint8Array([1, 2]), width: 2, height: 1, pageWidth: 20, pageHeight: 10 }]))
    expect(pdf.startsWith('%PDF')).toBe(true)
    expect(pdf).toContain('/Count 1')
  })
})
