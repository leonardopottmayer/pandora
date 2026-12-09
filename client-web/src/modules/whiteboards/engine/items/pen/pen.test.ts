import { describe, expect, it } from 'vitest'
import { localPoints, penItem, penType, simplified, smoothed, strokeBox } from './pen'

describe('pen', () => {
  it('keeps the points relative to the box, so resizing scales the stroke', () => {
    const item = penItem({ id: 'p', type: 'pen', rotation: 0, z: 1 }, [{ x: 10, y: 10 }, { x: 110, y: 60 }])
    expect(item).toMatchObject({ x: 8, y: 8, w: 104, h: 54 })
    expect(localPoints({ ...item, w: item.w * 2 })[1].x).toBeCloseTo(204, 0)
  })

  it('gives a straight line a height and rounds to 4 decimals', () => {
    const box = strokeBox([{ x: 0, y: 0 }, { x: 3, y: 0 }], 4)
    expect(box.h).toBe(4)
    expect(box.points).toEqual([0.2857, 0.5, 0.7143, 0.5])
  })

  it('smooths toward the pointer and simplifies a straight run to its ends', () => {
    expect(smoothed({ x: 0, y: 0 }, { x: 10, y: 10 })).toEqual({ x: 5, y: 5 })
    const line = Array.from({ length: 50 }, (_, i) => ({ x: i, y: i % 2 ? 0.1 : 0 }))
    expect(simplified(line, 0.5)).toEqual([line[0], line[49]])
    expect(simplified([{ x: 0, y: 0 }, { x: 5, y: 5 }, { x: 10, y: 0 }], 0.5)).toHaveLength(3)
  })

  it('is hit near its line only', () => {
    const item = penItem({ id: 'p', type: 'pen', rotation: 0, z: 1 }, [{ x: 0, y: 0 }, { x: 100, y: 100 }])
    expect(penType.hitTest(item, { x: 52, y: 50 }, 2)).toBe(true)
    expect(penType.hitTest(item, { x: 90, y: 10 }, 2)).toBe(false)
  })
})
