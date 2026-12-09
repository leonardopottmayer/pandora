import { describe, expect, it, vi } from 'vitest'
import { ImageCache, type Bitmap } from './images'
import { minimapFit, minimapToBoard } from './minimap'

const tick = () => new Promise((r) => setTimeout(r))

describe('ImageCache', () => {
  it('asks once per id and size, and picks the original only when drawn bigger than the preview', async () => {
    const load = vi.fn(async (_id: string, size: string): Promise<Bitmap> => ({ width: size === 'original' ? 2000 : 1024, height: 10 }))
    const onLoad = vi.fn()
    const cache = new ImageCache(load, onLoad)
    expect(cache.get('a', 500)).toBeNull()
    cache.get('a', 500)
    await tick()
    expect(load).toHaveBeenCalledTimes(1)
    expect(onLoad).toHaveBeenCalledTimes(1)
    expect((cache.get('a', 500) as Bitmap).width).toBe(1024)
    // Bigger: the preview stands in while the original loads.
    expect((cache.get('a', 1500) as Bitmap).width).toBe(1024)
    await tick()
    expect((cache.get('a', 1500) as Bitmap).width).toBe(2000)
    expect(load).toHaveBeenCalledTimes(2)
  })

  it('drops the least recently drawn beyond the budget, and marks failures broken', async () => {
    const close = vi.fn()
    const cache = new ImageCache(async (id) => (id === 'bad' ? Promise.reject(new Error()) : { width: 10, height: 10, close }), () => {}, 800)
    cache.get('a', 1)
    cache.get('b', 1)
    await tick()
    cache.get('a', 1)
    cache.get('c', 1)
    await tick()
    expect(close).toHaveBeenCalledTimes(1)
    expect(cache.usedBytes).toBe(800)
    expect(cache.get('a', 1)).not.toBeNull()
    cache.get('bad', 1)
    await tick()
    expect(cache.get('bad', 1)).toBe('broken')
  })
})

describe('minimap', () => {
  it('turns a point on it into a board position', () => {
    const fit = minimapFit({ x: -100, y: 0, w: 1000, h: 500 }, 200, 140)
    const p = minimapToBoard({ x: 100, y: 70 }, fit)
    expect(p.x).toBeCloseTo(400)
    expect(p.y).toBeCloseTo(250)
  })
})
