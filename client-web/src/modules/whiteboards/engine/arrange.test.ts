import { describe, expect, it } from 'vitest'
import { align, distribute, snap } from './arrange'

const boxes = new Map([
  ['a', { x: 0, y: 0, w: 10, h: 10 }],
  ['b', { x: 50, y: 20, w: 20, h: 10 }],
  ['c', { x: 100, y: 40, w: 10, h: 10 }],
])

describe('arrange', () => {
  it('aligns on the left edge of the box around them all', () => {
    const moves = align(boxes, 'left')
    expect(moves.get('b')).toEqual({ dx: -50, dy: 0 })
    expect(moves.get('a')).toEqual({ dx: 0, dy: 0 })
  })

  it('spaces them with equal gaps, the first and last staying', () => {
    // 110 wide, 40 used: two gaps of 35, so b starts at 45.
    const moves = distribute(boxes, 'horizontal')
    expect(moves.get('b')).toEqual({ dx: -5, dy: 0 })
    expect(moves.get('c')).toEqual({ dx: 0, dy: 0 })
  })
})

describe('snap', () => {
  const other = { x: 100, y: 100, w: 100, h: 50 }

  it('brings the nearest edge or center onto another box within the tolerance, with a guide', () => {
    // Left edge 3 units right of the other's left edge; top far off.
    const result = snap({ x: 103, y: 300, w: 40, h: 40 }, [other], 6)
    expect(result.dx).toBe(-3)
    expect(result.dy).toBe(0)
    expect(result.guides).toEqual([{ x1: 100, y1: 100, x2: 100, y2: 340 }])
  })

  it('centers snap to centers', () => {
    const result = snap({ x: 0, y: 106, w: 40, h: 40 }, [other], 6)
    // Its middle (126) is 1 off the other's (125).
    expect(result.dy).toBe(-1)
  })

  it('leaves the box alone past the tolerance', () => {
    expect(snap({ x: 160, y: 300, w: 30, h: 30 }, [other], 6)).toEqual({ dx: 0, dy: 0, guides: [] })
  })
})
