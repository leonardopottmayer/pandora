import { describe, expect, it } from 'vitest'
import { registerBuiltins } from '../../builtins'
import { parseDocument, type BoardItem } from '../../model'
import { itemType } from '../../registry'
import { ItemStore } from '../../store'
import { elbow, sidePort } from './routing'

registerBuiltins()

const box = (id: string, x: number): BoardItem => ({ id, type: 'shape', x, y: 0, w: 100, h: 100, rotation: 0, z: 1, data: { shape: 'basic.rectangle' } })

const connector = (data: Record<string, unknown>): BoardItem =>
  ({ id: 'c', type: 'connector', x: 0, y: 0, w: 0, h: 0, rotation: 0, z: 9, data: { routing: 'straight', ...data } })

const line = (store: ItemStore) => itemType('connector').line!(store.get('c')!)

describe('connectors', () => {
  it('reads a connector without a box from the document', () => {
    const { items, kept } = parseDocument({ items: [{ id: 'c', type: 'connector', z: 1, data: { from: { x: 0, y: 0 }, to: { x: 9, y: 9 } } }] }, (t) => t === 'connector')
    expect(items.map((i) => i.id)).toEqual(['c'])
    expect(kept).toEqual([])
  })

  it('runs between the facing sides of its items, whatever the order they load in', () => {
    const store = new ItemStore([connector({ from: { item: 'a', anchor: 'auto' }, to: { item: 'b', anchor: 'auto' } }), box('a', 0), box('b', 300)])
    const points = line(store)
    expect(points[0].x).toBeCloseTo(100, 2)
    expect(points[0].y).toBe(50)
    expect(points[points.length - 1].x).toBeCloseTo(300, 3)
  })

  it('follows an item that moves', () => {
    const store = new ItemStore([box('a', 0), box('b', 300), connector({ from: { item: 'a' }, to: { item: 'b', anchor: 'left' } })])
    store.set(box('b', 500))
    expect(line(store).at(-1)).toEqual({ x: 500, y: 50 })
  })

  it('names the connectors attached to items', () => {
    const store = new ItemStore([box('a', 0), box('b', 300), connector({ from: { item: 'a' }, to: { x: 0, y: 400 } })])
    expect(store.attachedTo(new Set(['a'])).map((i) => i.id)).toEqual(['c'])
    expect(store.attachedTo(new Set(['b']))).toEqual([])
  })

  it('moves only its free ends', () => {
    const c = connector({ from: { item: 'a' }, to: { x: 10, y: 20 } })
    expect(itemType('connector').translate!(c, 5, 5).data).toMatchObject({ from: { item: 'a' }, to: { x: 15, y: 25 } })
  })

  it('routes an elbow in right angles around its ends', () => {
    const path = elbow(sidePort(box('a', 0), 'right'), sidePort(box('b', 300), 'left'), [])
    expect(path.slice(1).every((q, i) => q.x === path[i].x || q.y === path[i].y)).toBe(true)
  })
})
