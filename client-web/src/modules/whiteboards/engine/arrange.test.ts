import { describe, expect, it } from 'vitest'
import { align, distribute } from './arrange'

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
