import { beforeAll, describe, expect, it, vi } from 'vitest'
import { registerBuiltins } from './builtins'
import { copyOf, deserialize, pasted, serialize } from './clipboard'
import { Engine } from './Engine'
import type { EngineHost } from './host'
import type { BoardItem } from './model'
import { ItemStore } from './store'
import { align, distribute, snap, stepOrder } from './tools/arrange'

registerBuiltins()

const sticky = (id: string, fields: Partial<BoardItem> = {}): BoardItem => ({
  id, type: 'sticky', x: 0, y: 0, w: 100, h: 100, rotation: 0, z: 1, ...fields,
})
const frame = (id: string, fields: Partial<BoardItem> = {}): BoardItem => ({
  id, type: 'frame', x: 0, y: 0, w: 1000, h: 1000, rotation: 0, z: 0, title: 'F', ...fields,
})
const group = (id: string, fields: Partial<BoardItem> = {}): BoardItem => ({
  id, type: 'group', x: 0, y: 0, w: 1, h: 1, rotation: 0, z: 5, ...fields,
})

describe('ItemStore containers', () => {
  it('places a group around its members and follows them', () => {
    const store = new ItemStore([sticky('a', { parent: 'g' }), sticky('b', { x: 300, parent: 'g' }), group('g')])
    expect(store.get('g')).toMatchObject({ x: 0, y: 0, w: 400, h: 100 })
    store.set({ ...store.get('b')!, y: 200 })
    expect(store.get('g')).toMatchObject({ h: 300 })
  })

  it('selects through nested groups to the outermost, not through frames', () => {
    const store = new ItemStore([frame('f'), group('outer', { parent: 'f' }), group('inner', { parent: 'outer' }), sticky('a', { parent: 'inner' })])
    expect(store.outermost(store.get('a')!).id).toBe('outer')
    expect(store.descendants(['f']).sort()).toEqual(['a', 'inner', 'outer'])
  })

  it('draws frames below everything, whatever their z', () => {
    const store = new ItemStore([sticky('a', { z: 1 }), frame('f', { z: 99 })])
    expect(store.all().map((i) => i.id)).toEqual(['f', 'a'])
  })
})

describe('arrange', () => {
  const boxes = new Map([
    ['a', { x: 0, y: 0, w: 100, h: 50 }],
    ['b', { x: 200, y: 100, w: 50, h: 50 }],
    ['c', { x: 500, y: 30, w: 100, h: 100 }],
  ])

  it('aligns to the left and the middle', () => {
    expect(align(boxes, 'left').get('c')).toEqual({ dx: -500, dy: 0 })
    expect(align(boxes, 'middle').get('a')).toEqual({ dx: 0, dy: 50 })
  })

  it('distributes with equal gaps, ends fixed', () => {
    const moves = distribute(boxes, 'horizontal')
    expect(moves.get('a')).toEqual({ dx: 0, dy: 0 })
    expect(moves.get('c')).toEqual({ dx: 0, dy: 0 })
    // 600 wide, 250 used: two gaps of 175, so b starts at 275.
    expect(moves.get('b')).toEqual({ dx: 75, dy: 0 })
  })

  it('steps past the next overlapping item only', () => {
    const items = [sticky('a', { z: 1 }), sticky('far', { x: 900, z: 2 }), sticky('b', { z: 3 }), sticky('c', { z: 4 })]
    const store = new ItemStore(items)
    const zs = stepOrder(store.all(), new Set(['a']), (id) => store.box(id)!, true)
    expect(zs.get('a')).toBeGreaterThan(3)
    expect(zs.get('a')).toBeLessThan(4)
    expect(stepOrder(store.all(), new Set(['c']), (id) => store.box(id)!, true).size).toBe(0)
  })

  it('snaps to the nearest edge or center within the tolerance only', () => {
    const others = [{ x: 0, y: 0, w: 100, h: 100 }]
    const near = snap({ x: 104, y: 300, w: 50, h: 50 }, others, 6)
    expect(near.dx).toBe(-4)
    expect(near.guides).toHaveLength(1)
    const far = snap({ x: 110, y: 300, w: 50, h: 50 }, others, 6)
    expect(far).toMatchObject({ dx: 0, dy: 0, guides: [] })
  })
})

describe('clipboard', () => {
  const connector = (id: string, from: unknown, to: unknown): BoardItem => ({ id, type: 'connector', x: 0, y: 0, w: 1, h: 1, rotation: 0, z: 9, from, to })

  it('copies members and connectors, frees ends left behind, and pastes with new ids', () => {
    const store = new ItemStore([
      sticky('a', { parent: 'g' }),
      sticky('b', { x: 300, parent: 'g' }),
      group('g'),
      sticky('out', { x: 600 }),
      connector('ab', { item: 'a' }, { item: 'b' }),
      connector('bo', { item: 'b' }, { item: 'out' }),
    ])
    const copied = deserialize(serialize(copyOf(['g'], store)))!
    expect(copied.map((i) => i.id).sort()).toEqual(['a', 'ab', 'b', 'bo', 'g'])
    const freed = copied.find((i) => i.id === 'bo')!.to as { x: number; y: number }
    expect(freed.x).toBeCloseTo(600, 2)
    expect(freed.y).toBe(50)
    expect(copied.find((i) => i.id === 'g')!.x).toBeUndefined()

    const added = pasted(copied, 20, 20, 100)
    const ids = new Set(added.map((i) => i.id))
    expect([...ids].some((id) => ['a', 'b', 'g'].includes(id))).toBe(false)
    const a = added.find((i) => i.text === undefined && i.type === 'sticky' && i.x === 20)!
    expect(ids.has(a.parent as string)).toBe(true)
    const ab = added.find((i) => i.type === 'connector' && 'item' in (i.to as object))!
    expect(ids.has((ab.from as { item: string }).item)).toBe(true)
    expect((added.find((i) => i.type === 'connector' && !('item' in (i.to as object)))!.to as { x: number }).x).toBeCloseTo(620, 2)
  })
})

describe('Engine with frames and groups', () => {
  beforeAll(() => {
    // jsdom draws nothing: a context that accepts every call.
    const ctx = new Proxy({}, { get: (_, key) => (key === 'measureText' ? () => ({ width: 10 }) : () => {}), set: () => true })
    HTMLCanvasElement.prototype.getContext = vi.fn(() => ctx) as never
    globalThis.ResizeObserver ??= class {
      observe() {}
      disconnect() {}
    } as never
    HTMLElement.prototype.setPointerCapture = () => {}
    HTMLElement.prototype.hasPointerCapture = () => false
  })

  const host = (): EngineHost => ({
    color: () => '#ffffff',
    fontFamily: 'sans-serif',
    onChange: () => {},
    onStateChange: () => {},
    onEditText: () => {},
    onEditTitle: () => {},
    onShortcuts: () => {}, onFind: () => {}, onMissingItem: () => {}, text: () => '',
    openLink: () => {},
    image: () => new Promise(() => {}),
    uploadImage: async () => ({ id: 'img', name: 'a.png', width: 1600, height: 800 }),
  })

  /** An engine at zoom 1 with the board origin at the container's top-left. */
  function open(items: BoardItem[]) {
    const engine = new Engine(document.createElement('div'), host(), { version: 1, items })
    Object.assign((engine as unknown as { view: object }).view, { x: 0, y: 0, zoom: 1 })
    const el = (engine as unknown as { container: HTMLElement }).container
    const fire = (type: string, x: number, y: number, extra: object = {}) =>
      el.dispatchEvent(Object.assign(new MouseEvent(type, { clientX: x, clientY: y, button: 0, bubbles: true, ...extra }), { pointerId: 1 }))
    const drag = (from: [number, number], to: [number, number], extra: object = {}) => {
      fire('pointerdown', ...from, extra)
      fire('pointermove', (from[0] + to[0]) / 2, (from[1] + to[1]) / 2, extra)
      fire('pointermove', ...to, extra)
      fire('pointerup', ...to, extra)
    }
    return { engine, drag, items: () => engine.getDocument().items }
  }
  const find = (items: BoardItem[], id: string) => items.find((i) => i.id === id)!

  it('joins a frame on drop and leaves it when dragged out', () => {
    const { engine, drag, items } = open([frame('f', { x: 500, y: 0, w: 400, h: 400 }), sticky('a')])
    drag([50, 50], [650, 150])
    expect(find(items(), 'a').parent).toBe('f')
    drag([650, 150], [50, 150])
    expect(find(items(), 'a').parent).toBeUndefined()
    engine.undo()
    expect(find(items(), 'a').parent).toBe('f')
  })

  it('moves a frame with its contents and free connector ends of a group', () => {
    const { drag, items } = open([
      frame('f', { w: 400, h: 400 }),
      sticky('a', { x: 100, y: 100, parent: 'f' }),
      { id: 'c', type: 'connector', z: 3, from: { x: 120, y: 300 }, to: { x: 200, y: 300 }, parent: 'g' } as unknown as BoardItem,
      sticky('b', { x: 250, y: 100, parent: 'g' }),
      group('g', { parent: 'f' }),
    ])
    // Grab the frame by its border.
    drag([0, 200], [100, 250])
    expect(find(items(), 'f')).toMatchObject({ x: 100, y: 50 })
    expect(find(items(), 'a')).toMatchObject({ x: 200, y: 150 })
    expect(find(items(), 'b')).toMatchObject({ x: 350, y: 150 })
    expect(find(items(), 'c').from).toEqual({ x: 220, y: 350 })
  })

  it('drops items into a swimlane inside a frame, moves the pool with them and drags a lane line (spec Q7 D2)', () => {
    const pool = {
      id: 'p', type: 'swimlane', x: 100, y: 100, w: 600, h: 400, rotation: 0, z: 1, parent: 'f', title: 'P',
      direction: 'horizontal', lanes: [{ title: 'A', size: 1 }, { title: 'B', size: 1 }],
    } as BoardItem
    const { engine, drag, items } = open([frame('f'), pool, sticky('a', { x: 800, y: 800 })])
    // Into the pool, not just the frame around it.
    drag([850, 850], [450, 250])
    expect(find(items(), 'a').parent).toBe('p')
    // Grabbed by its title strip, the pool carries its items and stays in the frame.
    drag([110, 300], [160, 300])
    expect(find(items(), 'p')).toMatchObject({ x: 150, parent: 'f' })
    expect(find(items(), 'a').x).toBe(450)
    // The line between the lanes (y 300) moved down to 400, one undo step.
    drag([500, 300], [500, 400])
    expect((find(items(), 'p').lanes as { size: number }[]).map((l) => l.size)).toEqual([300, 100])
    engine.undo()
    expect((find(items(), 'p').lanes as { size: number }[]).map((l) => l.size)).toEqual([1, 1])
  })

  it('selects a group on click, groups, ungroups, and deletes a frame with its contents in one undo step', () => {
    const { engine, drag, items } = open([frame('f', { w: 600, h: 400 }), sticky('a', { x: 100, y: 100, parent: 'f' }), sticky('b', { x: 300, y: 100, parent: 'f' })])
    engine.select(['a', 'b'])
    engine.group()
    const groupId = items().find((i) => i.type === 'group')!.id
    expect(find(items(), groupId).parent).toBe('f')
    expect(find(items(), 'a').parent).toBe(groupId)
    // A click on a member selects the group; dragging moves both.
    drag([150, 150], [160, 150])
    expect(find(items(), 'b').x).toBe(310)
    engine.ungroup()
    expect(find(items(), 'a').parent).toBe('f')
    expect(items().some((i) => i.type === 'group')).toBe(false)

    engine.select(['f'])
    engine.deleteSelection()
    expect(items()).toHaveLength(0)
    engine.undo()
    expect(items().map((i) => i.id).sort()).toEqual(['a', 'b', 'f'])
    expect(find(items(), 'a').parent).toBe('f')
  })

  it('aligns, duplicates and orders a selection', () => {
    const { engine, items } = open([sticky('a', { z: 1 }), sticky('b', { x: 50, y: 300, z: 2 })])
    engine.select(['a', 'b'])
    engine.align('left')
    expect(find(items(), 'b').x).toBe(0)
    engine.duplicate()
    expect(items()).toHaveLength(4)
    expect(items().filter((i) => i.x === 20)).toHaveLength(2)
    engine.select(['a'])
    engine.orderStep(true)
    expect(find(items(), 'a').z).toBeGreaterThan(1)
  })

  it('draws a stroke with the pen and erases only strokes, as one undo step', () => {
    const { engine, drag, items } = open([sticky('a', { x: 300, y: 0 })])
    engine.setTool('pen')
    drag([10, 10], [110, 60])
    drag([10, 100], [110, 100])
    const pens = items().filter((i) => i.type === 'pen')
    expect(pens).toHaveLength(2)
    expect((pens[0].points as number[]).every((n) => n >= 0 && n <= 1)).toBe(true)
    engine.setTool('eraser')
    // Across both strokes and the sticky.
    drag([60, 0], [60, 150])
    drag([350, 50], [360, 60])
    expect(items().map((i) => i.type)).toEqual(['sticky'])
    engine.undo()
    expect(items().filter((i) => i.type === 'pen')).toHaveLength(2)
  })

  it('places an uploaded image fit within 800 and keeps its proportions on resize unless Shift is held', async () => {
    const { engine, drag, items } = open([])
    engine.uploadImages([new File([''], 'a.png', { type: 'image/png' })], { x: 400, y: 200 })
    await new Promise((r) => setTimeout(r))
    const image = items()[0]
    expect(image).toMatchObject({ type: 'image', image: 'img', name: 'a.png', w: 800, h: 400, x: 0, y: 0 })
    // The bottom-right handle, dragged wider only.
    drag([800, 400], [1000, 400])
    expect(find(items(), image.id)).toMatchObject({ w: 1000, h: 500 })
    drag([1000, 500], [1000, 300], { shiftKey: true })
    expect(find(items(), image.id)).toMatchObject({ w: 1000, h: 300 })
  })
})
