import { beforeAll, describe, expect, it, vi } from 'vitest'
import { registerBuiltins } from './builtins'
import { Engine } from './Engine'
import type { EngineHost } from './host'
import { connectorType } from './items/connector/connector'
import { crossings, distanceTo, route, type Port } from './items/connector/routing'
import type { BoardItem } from './model'
import type { DrawEnv } from './registry'

registerBuiltins()

const free = (x: number, y: number, dir: Port['dir'] = null): Port => ({ point: { x, y }, dir })

describe('routes through waypoints (W2 D3)', () => {
  const via = [{ x: 100, y: 80 }]

  it('passes a straight, an elbow and a curved line through the bends', () => {
    for (const routing of ['straight', 'elbow', 'curved'] as const) {
      const { line } = route(free(0, 0, { x: 1, y: 0 }), free(200, 0, { x: -1, y: 0 }), routing, [], via)
      expect(distanceTo(via[0], line)).toBeLessThan(0.01)
    }
  })

  it('keeps an elbow at right angles', () => {
    const { line } = route(free(0, 0, { x: 1, y: 0 }), free(200, 0, { x: -1, y: 0 }), 'elbow', [], via)
    for (let i = 1; i < line.length; i++) expect(line[i].x === line[i - 1].x || line[i].y === line[i - 1].y).toBe(true)
  })

  it('finds where two lines cross, not where they only touch', () => {
    expect(crossings([{ x: 0, y: 0 }, { x: 100, y: 0 }], [[{ x: 50, y: -50 }, { x: 50, y: 50 }]])).toEqual([{ x: 50, y: 0 }])
    expect(crossings([{ x: 0, y: 0 }, { x: 100, y: 0 }], [[{ x: 100, y: 0 }, { x: 100, y: 50 }]])).toEqual([])
  })
})

describe('line jumps (W2 D4)', () => {
  it('jumps over the connector below where they cross', () => {
    const connector = (id: string, z: number, from: object, to: object) =>
      connectorType.place!({ id, type: 'connector', x: 0, y: 0, w: 1, h: 1, rotation: 0, z, ...connectorType.create({}), from, to }, () => undefined)
    const lower = connector('l', 1, { x: 50, y: -50 }, { x: 50, y: 50 })
    const upper = connector('u', 2, { x: 0, y: 0 }, { x: 100, y: 0 })
    let arcs = 0
    const ctx = new Proxy({}, { get: (_, key) => (key === 'arc' ? () => arcs++ : () => {}), set: () => true })
    const env = { ctx, host: { color: () => '#000' }, zoom: 1, lod: false } as unknown as DrawEnv
    connectorType.draw(upper, { ...env, under: () => [lower] })
    expect(arcs).toBe(1)
    connectorType.draw(upper, env)
    expect(arcs).toBe(1)
  })
})

describe('Engine W2', () => {
  beforeAll(() => {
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
    uploadImage: async () => null,
  })
  const sticky = (id: string, fields: Partial<BoardItem> = {}): BoardItem => ({
    id, type: 'sticky', x: 0, y: 0, w: 100, h: 100, rotation: 0, z: 1, style: { fill: 'yellow', fontSize: 'auto' }, text: [], ...fields,
  })
  const connector = (fields: object): BoardItem =>
    ({ id: 'c', type: 'connector', z: 5, routing: 'straight', from: { x: 0, y: 300 }, to: { x: 200, y: 300 }, ...fields }) as unknown as BoardItem

  function open(initial: BoardItem[]) {
    const engine = new Engine(document.createElement('div'), host(), { version: 1, items: initial })
    Object.assign((engine as unknown as { view: object }).view, { x: 0, y: 0, zoom: 1 })
    const el = (engine as unknown as { container: HTMLElement }).container
    const fire = (type: string, x: number, y: number) =>
      el.dispatchEvent(Object.assign(new MouseEvent(type, { clientX: x, clientY: y, button: 0, bubbles: true }), { pointerId: 1 }))
    const drag = (from: [number, number], to: [number, number]) => {
      fire('pointerdown', ...from)
      fire('pointermove', (from[0] + to[0]) / 2, (from[1] + to[1]) / 2)
      fire('pointermove', ...to)
      fire('pointerup', ...to)
    }
    const click = (x: number, y: number) => {
      fire('pointerdown', x, y)
      fire('pointerup', x, y)
    }
    const items = () => engine.getDocument().items
    const get = (id: string) => items().find((i) => i.id === id)
    return { engine, drag, click, fire, items, get }
  }

  it('adds a connected copy on the side of a dot, past an item in the way, as one undo step', () => {
    const { engine, click, items } = open([sticky('a', { text: [{ type: 'paragraph', runs: [{ text: 'Hi' }] }] }), sticky('b', { x: 180 })])
    engine.select(['a'])
    click(114, 50)
    const copy = items().find((i) => i.type === 'sticky' && i.id !== 'a' && i.id !== 'b')!
    expect(copy).toMatchObject({ x: 360, y: 0, w: 100, h: 100, style: { fill: 'yellow' }, text: [] })
    expect(items().find((i) => i.type === 'connector')).toMatchObject({ from: { item: 'a', anchor: 'right' }, to: { item: copy.id, anchor: 'left' } })
    engine.undo()
    expect(items().map((i) => i.id)).toEqual(['a', 'b'])
  })

  it('bends a connector from the middle of a stretch and takes the bend out with a double-click', () => {
    const { engine, drag, fire, get } = open([connector({})])
    engine.select(['c'])
    drag([100, 300], [100, 380])
    expect(get('c')!.waypoints).toEqual([100, 380])
    engine.undo()
    expect(get('c')!.waypoints).toBeUndefined()
    engine.redo()
    fire('dblclick', 100, 380)
    expect(get('c')!.waypoints).toBeUndefined()
  })

  it('moves the bends with a connector whose two ends move, not with one end', () => {
    const c = connector({ from: { item: 'a', anchor: 'auto' }, to: { item: 'b', anchor: 'auto' }, waypoints: [200, 200] })
    const { engine, drag, get } = open([sticky('a'), sticky('b', { x: 400 }), c])
    engine.select(['a'])
    drag([50, 50], [50, 150])
    expect(get('c')!.waypoints).toEqual([200, 200])
    engine.select(['a', 'b'])
    drag([50, 150], [150, 250])
    expect(get('c')!.waypoints).toEqual([300, 300])
  })

  it('drops the bends on a new routing and on reset', () => {
    const { engine, get } = open([connector({ waypoints: [100, 380] })])
    engine.select(['c'])
    engine.setStyle('routing', 'straight')
    expect(get('c')!.waypoints).toEqual([100, 380])
    engine.setStyle('routing', 'elbow')
    expect(get('c')!.waypoints).toBeUndefined()
    engine.undo()
    engine.resetPath()
    expect(get('c')!.waypoints).toBeUndefined()
  })

  it('keeps line jumps in the board settings', () => {
    const { engine } = open([])
    engine.setLineJumps(true)
    expect(engine.getDocument().board).toEqual({ lineJumps: true })
    engine.setLineJumps(false)
    expect(engine.getDocument().board).toBeUndefined()
  })
})
