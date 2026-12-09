import { describe, expect, it } from 'vitest'
import { registerBuiltins } from '../../builtins'
import { History, RemoveItems } from '../../commands'
import { bounds, type Point, type Rect } from '../../geometry'
import { parseDocument, type BoardItem } from '../../model'
import { itemType } from '../../registry'
import { ItemStore } from '../../store'
import { placementOf } from './connector'
import { distanceTo, elbow, facingSide, midpoint, outlinePort, port, sidePort, type ConnectorEnd } from './routing'

registerBuiltins()

const box = (id: string, fields: Partial<BoardItem> = {}): BoardItem => ({
  id, type: 'shape', shape: 'basic.rectangle', x: 0, y: 0, w: 100, h: 100, rotation: 0, z: 1, ...fields,
})

const connector = (from: ConnectorEnd, to: ConnectorEnd, fields: Partial<BoardItem> = {}): BoardItem => ({
  id: 'c', type: 'connector', x: 0, y: 0, w: 1, h: 1, rotation: 0, z: 9, from, to, routing: 'straight', ...fields,
})

const near = (a: Point, b: Point) => {
  expect(a.x).toBeCloseTo(b.x, 3)
  expect(a.y).toBeCloseTo(b.y, 3)
}

/** Whether an axis-aligned path runs through the inside of a box. */
const crosses = (path: Point[], r: Rect) =>
  path.slice(1).some((q, i) => {
    const p = path[i]
    return Math.max(p.x, q.x) > r.x + 1 && Math.min(p.x, q.x) < r.x + r.w - 1 && Math.max(p.y, q.y) > r.y + 1 && Math.min(p.y, q.y) < r.y + r.h - 1
  })

const axisAligned = (path: Point[]) => path.slice(1).every((q, i) => q.x === path[i].x || q.y === path[i].y)

describe('connector anchors', () => {
  it('puts the sides in the middle of the box, turning with the item', () => {
    near(sidePort(box('a'), 'right').point, { x: 100, y: 50 })
    const turned = sidePort(box('a', { rotation: 90 }), 'top')
    near(turned.point, { x: 100, y: 50 })
    near(turned.dir!, { x: 1, y: 0 })
  })

  it('uses the shape\'s own spots: a triangle\'s top is its apex, its right is on the slanted side', () => {
    const triangle = box('t', { shape: 'basic.triangle' })
    near(sidePort(triangle, 'top').point, { x: 50, y: 0 })
    near(sidePort(triangle, 'right').point, { x: 75, y: 50 })
  })

  it('auto picks the facing side for elbows and the outline toward the other end otherwise', () => {
    const a = box('a')
    expect(facingSide(a, { x: 500, y: 60 })).toBe('right')
    expect(facingSide(a, { x: 40, y: -300 })).toBe('top')
    const find = (id: string) => (id === 'a' ? a : undefined)
    near(port({ item: 'a' }, { x: 500, y: 50 }, 'elbow', find)!.point, { x: 100, y: 50 })
    // Toward a point up and to the right, the line leaves through the top edge at 45 degrees.
    near(outlinePort(a, { x: 150, y: -50 }).point, { x: 100, y: 0 })
    const ellipse = box('e', { shape: 'basic.ellipse' })
    expect(Math.hypot(outlinePort(ellipse, { x: 200, y: 200 }).point.x - 50, outlinePort(ellipse, { x: 200, y: 200 }).point.y - 50)).toBeCloseTo(50, 0)
  })

  it('an end on an item not on the board has no spot', () => {
    expect(port({ item: 'gone' }, { x: 0, y: 0 }, 'straight', () => undefined)).toBeNull()
  })
})

describe('elbow routing', () => {
  const a = box('a')
  const pairs: [string, BoardItem, string, string][] = [
    ['side by side', box('b', { x: 300 }), 'right', 'left'],
    ['one below', box('b', { y: 300 }), 'bottom', 'top'],
    ['both right sides', box('b', { x: 300, y: 300 }), 'right', 'right'],
    ['facing away', box('b', { x: 300 }), 'left', 'right'],
    ['top to bottom of one above', box('b', { y: -300 }), 'bottom', 'top'],
  ]

  it.each(pairs)('%s: runs straight lines and never through either item', (_name, b, fromSide, toSide) => {
    const path = elbow(sidePort(a, fromSide as never), sidePort(b, toSide as never), [bounds(a), bounds(b)])
    expect(axisAligned(path)).toBe(true)
    expect(crosses(path, bounds(a))).toBe(false)
    expect(crosses(path, bounds(b))).toBe(false)
    near(path[0], sidePort(a, fromSide as never).point)
    near(path[path.length - 1], sidePort(b, toSide as never).point)
  })

  it('takes the straight line when the ends face each other on one level', () => {
    const path = elbow(sidePort(a, 'right'), sidePort(box('b', { x: 300 }), 'left'), [])
    expect(path).toHaveLength(2)
  })

  it('goes between two free points with one or two bends', () => {
    const path = elbow({ point: { x: 0, y: 0 }, dir: null }, { point: { x: 200, y: 100 }, dir: null }, [])
    expect(axisAligned(path)).toBe(true)
    expect(path.length).toBeLessThanOrEqual(4)
  })

  it('still answers when the items overlap', () => {
    const b = box('b', { x: 50, y: 50 })
    const path = elbow(sidePort(a, 'right'), sidePort(b, 'left'), [bounds(a), bounds(b)])
    expect(path.length).toBeGreaterThanOrEqual(2)
  })
})

describe('connector item', () => {
  const store = () => new ItemStore([box('a'), box('b', { x: 300 }), connector({ item: 'a' }, { item: 'b' })])

  it('is placed between its items and drawn with its box around the line', () => {
    const c = store().get('c')!
    const line = placementOf(c)!.route.line
    near(line[0], { x: 100, y: 50 })
    near(line[line.length - 1], { x: 300, y: 50 })
    expect(c.x).toBeLessThan(100)
    expect(c.x + c.w).toBeGreaterThan(300)
  })

  it('follows an item when it moves and when it is resized', () => {
    const s = store()
    s.set(box('b', { x: 300, y: 200 }))
    near(placementOf(s.get('c')!)!.route.line.at(-1)!, outlinePort(s.get('b')!, { x: 50, y: 50 }).point)
    s.set(box('a', { w: 200 }))
    const first = placementOf(s.get('c')!)!.route.line[0]
    expect(first.x).toBeGreaterThan(150)
  })

  it('is hit near its line, not elsewhere in its box', () => {
    const c = store().get('c')!
    const hit = (p: Point) => itemType('connector').hitTest(c, { x: p.x - c.x, y: p.y - c.y }, 4)
    expect(hit({ x: 200, y: 52 })).toBe(true)
    expect(hit({ x: 200, y: 80 })).toBe(false)
  })

  it('places its label on the middle of the line', () => {
    const c = new ItemStore([
      box('a'), box('b', { x: 300 }),
      connector({ item: 'a' }, { item: 'b' }, { label: [{ type: 'paragraph', content: [{ text: 'yes' }] }] }),
    ]).get('c')!
    const label = itemType('connector').textBox(c)!
    near({ x: c.x + label.x + label.w / 2, y: c.y + label.y + label.h / 2 }, midpoint(placementOf(c)!.route.line))
  })

  it('works out its place whatever order the items come in', () => {
    const s = new ItemStore([connector({ item: 'a' }, { item: 'b' }), box('a'), box('b', { x: 300 })])
    near(placementOf(s.get('c')!)!.route.line[0], { x: 100, y: 50 })
  })

  it('drawing does not change its route', () => {
    const c = new ItemStore([
      box('a'), box('b', { x: 300 }),
      connector({ item: 'a' }, { item: 'b' }, { routing: 'elbow', style: { startArrow: 'none', endArrow: 'triangle' } }),
    ]).get('c')!
    const before = placementOf(c)!.route.line.map((p) => ({ ...p }))
    // A context that accepts every call; only the route matters here.
    const ctx = new Proxy({}, { get: (_t, key) => (key === 'measureText' ? () => ({ width: 0 }) : () => {}), set: () => true })
    const env = { ctx, zoom: 1, lod: false, host: { color: () => '#000', font: () => '', fontFamily: '' } }
    itemType('connector').draw(c, env as never)
    expect(placementOf(c)!.route.line).toEqual(before)
  })

  it('moves only its free ends', () => {
    const c = connector({ item: 'a' }, { x: 500, y: 500 })
    expect(itemType('connector').translate!(c, 10, 20)).toEqual({ to: { x: 510, y: 520 } })
  })

  it('comes back with its items on undo', () => {
    const s = store()
    const history = new History(s)
    history.run(new RemoveItems([s.get('a')!, s.get('c')!]))
    expect(s.has('c')).toBe(false)
    expect(s.hangingOn(['b'])).toEqual([])
    history.undo()
    expect(s.hangingOn(['a'])).toEqual(['c'])
    near(placementOf(s.get('c')!)!.route.line[0], { x: 100, y: 50 })
  })

  it('loads without a position of its own', () => {
    const doc = parseDocument({ version: 1, items: [{ id: 'c', type: 'connector', z: 1, from: { x: 0, y: 0 }, to: { x: 9, y: 9 } }] })
    expect(doc.items).toHaveLength(1)
  })

  it('a point near the line is close by its distance', () => {
    expect(distanceTo({ x: 5, y: 3 }, [{ x: 0, y: 0 }, { x: 10, y: 0 }])).toBe(3)
  })
})
