import { describe, expect, it } from 'vitest'
import { penItem, simplified } from './pen'

describe('pen', () => {
  it('keeps a stroke as its box and points from 0 to 1, with half the line around them', () => {
    const item = penItem({ id: 'p', z: 1 }, { stroke: 'black', strokeWidth: 'm' }, [{ x: 0, y: 0 }, { x: 100, y: 50 }])
    expect([item.x, item.y, item.w, item.h]).toEqual([-2, -2, 104, 54])
    expect(item.data.points).toEqual([0.0192, 0.037, 0.9808, 0.963])
  })

  it('drops points that sit on the line', () => {
    expect(simplified([{ x: 0, y: 0 }, { x: 5, y: 0.1 }, { x: 10, y: 0 }], 1)).toHaveLength(2)
  })
})
