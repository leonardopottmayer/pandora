import { beforeAll, describe, expect, it, vi } from 'vitest'
import { registerBuiltins } from './builtins'
import { copyOf, pasted } from './clipboard'
import { Engine } from './Engine'
import type { EngineHost } from './host'
import type { BoardItem } from './model'
import { balanceBoth, layoutTree } from './tree'

registerBuiltins()

const node = (id: string, x: number, y: number, fields: Partial<BoardItem> = {}): BoardItem => ({
  id, type: 'shape', shape: 'basic.rectangle', x, y, w: 100, h: 40, rotation: 0, z: 1, style: { fill: 'white', stroke: 'gray' }, text: [], ...fields,
})

/** A root R, its children A and B, and A's child A1, all 100 × 40: the backend's BoardTreesTests cases. */
const tree = (layout: string, a: [number, number], b: [number, number], aFields: Partial<BoardItem> = {}) => [
  node('r', 0, 0, { treeLayout: layout }),
  node('a', ...a, { treeParent: 'r', ...aFields }),
  node('b', ...b, { treeParent: 'r' }),
  node('a1', 0, 0, { treeParent: 'a' }),
]

describe('tree layout (W3 D2, D3)', () => {
  const laid = (items: BoardItem[]) =>
    Object.fromEntries(layoutTree(items[0], (id) => items.filter((i) => i.treeParent === id)).entries())

  it.each([
    ['right', [0, 0], [0, 100], { a: [180, -30], b: [180, 30], a1: [360, -30] }],
    ['down', [0, 0], [200, 0], { a: [-60, 100], b: [60, 100], a1: [-60, 200] }],
    ['both', [200, 0], [-200, 0], { a: [180, 0], b: [-180, 0], a1: [360, 0] }],
  ] as const)('places every node from the root, %s', (layout, a, b, expected) => {
    const at = laid(tree(layout, [...a], [...b]))
    for (const [id, [x, y]] of Object.entries(expected)) expect(at[id], id).toEqual({ x, y })
  })

  it('keeps the siblings in their order and leaves a collapsed subtree out', () => {
    const at = laid(tree('right', [0, 100], [0, 0], { collapsed: true }))
    expect(at.b).toEqual({ x: 180, y: -30 })
    expect(at.a).toEqual({ x: 180, y: 30 })
    expect(at.a1).toBeUndefined()
  })

  it('splits the root children when the layout turns to both', () => {
    const items = laidOut().map((i) => (i.id === 'r' ? { ...i, treeLayout: 'both' } : i))
    const moved = balanceBoth(items[0], items.filter((i) => i.treeParent === 'r'))
    expect(moved.map((p) => [p.id, p.after.x])).toEqual([['b', -180]])
  })
})

/** The right-hand tree as laid out. */
const laidOut = () => tree('right', [180, -30], [180, 30]).map((i) => (i.id === 'a1' ? { ...i, x: 360, y: -30 } : i))

describe('Engine W3', () => {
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

  const edited: string[] = []
  const host = (): EngineHost => ({
    color: () => '#ffffff',
    fontFamily: 'sans-serif',
    onChange: () => {},
    onStateChange: () => {},
    onEditText: (item) => edited.push(item.id),
    onEditTitle: () => {},
    onShortcuts: () => {}, onFind: () => {}, onMissingItem: () => {}, text: () => '',
    openLink: () => {},
    image: () => new Promise(() => {}),
    uploadImage: async () => null,
  })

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
    const key = (k: string) => el.dispatchEvent(new KeyboardEvent('keydown', { key: k, bubbles: true }))
    const items = () => engine.getDocument().items
    const get = (id: string) => items().find((i) => i.id === id)!
    const kids = (id: string) => items().filter((i) => i.treeParent === id)
    return { engine, drag, click, key, items, get, kids }
  }

  it('Tab adds a child and a sibling goes right after its node, each one undo step, laid out', () => {
    const { engine, key, get, kids } = open([node('r', 0, 0)])
    engine.select(['r'])
    key('Tab')
    const [a] = kids('r')
    expect(get('r').treeLayout).toBe('right')
    expect(a).toMatchObject({ x: 180, y: 0, w: 100, h: 40, text: [] })
    expect(edited.at(-1)).toBe(a.id)
    engine.addTreeNode(a.id, 'child')
    engine.addTreeNode(a.id, 'sibling')
    const [first, second] = kids('r').sort((p, q) => p.y - q.y)
    expect(first.id).toBe(a.id)
    expect(first.y).toBe(-30)
    expect(second.y).toBe(30)
    engine.undo()
    expect(kids('r').map((k) => k.id)).toEqual([a.id])
    expect(get(a.id).y).toBe(0)
    engine.undo()
    engine.undo()
    expect(kids('r')).toEqual([])
    expect(get('r').treeLayout).toBeUndefined()
  })

  it('gives a mind map the catalog shapes and a color per branch, kept down the branch', () => {
    const { engine, kids, get } = open([node('r', 0, 0, { shape: 'mindmap.root', w: 200, h: 90, style: { fill: 'blue', stroke: 'gray' } })])
    engine.addTreeNode('r', 'child')
    engine.addTreeNode('r', 'child')
    const [one, two] = kids('r').sort((p, q) => p.y - q.y)
    expect(one).toMatchObject({ shape: 'mindmap.topic', w: 160, h: 60, style: { fill: 'white', stroke: 'blue' } })
    expect(two.style).toMatchObject({ stroke: 'green' })
    engine.addTreeNode(one.id, 'child')
    expect(kids(one.id)[0]).toMatchObject({ shape: 'mindmap.subtopic', style: { stroke: 'blue' } })
    expect(get('r').treeLayout).toBe('right')
  })

  it('collapses a branch from its circle and opens it again, hiding what is under it', () => {
    const { engine, click, get } = open(laidOut())
    const itemAt = (x: number, y: number) => (engine as unknown as { itemAt(p: object): BoardItem | null }).itemAt({ x, y })
    engine.select(['a'])
    // A's "−" sits 30 px right of its right side.
    click(310, -10)
    expect(get('a').collapsed).toBe(true)
    expect(itemAt(410, -10)).toBeNull()
    click(310, -10)
    expect(get('a').collapsed).toBeUndefined()
    expect(itemAt(410, -10)?.id).toBe('a1')
  })

  it('drops a node on another to move it there, never into its own subtree, and reorders by position', () => {
    const { engine, drag, get } = open(laidOut())
    engine.select(['b'])
    drag([230, 50], [230, -10])
    // Dropped on A: B is A's last child, after A1.
    expect(get('b').treeParent).toBe('a')
    expect(get('b')).toMatchObject({ x: 360, y: 30 })
    engine.undo()
    engine.select(['a'])
    drag([230, -10], [410, -10])
    expect(get('a').treeParent).toBe('r')
    engine.select(['b'])
    drag([230, 50], [230, -60])
    expect(get('b').y).toBeLessThan(get('a').y)
  })

  it('takes a node dragged far from its tree out of it', () => {
    const { engine, drag, get } = open(laidOut())
    engine.select(['b'])
    drag([230, 50], [1230, 50])
    expect(get('b').treeParent).toBeUndefined()
    expect(get('b').x).toBe(1180)
  })

  it('deletes a node with its subtree, and copies a subtree with its links', () => {
    const { engine, items } = open(laidOut())
    const copied = copyOf(['a'], (engine as unknown as { store: Parameters<typeof copyOf>[1] }).store)
    expect(copied.map((i) => i.id).sort()).toEqual(['a', 'a1'])
    expect(copied.find((i) => i.id === 'a')).toMatchObject({ treeLayout: 'right' })
    expect(copied.find((i) => i.id === 'a')!.treeParent).toBeUndefined()
    const fresh = pasted(copied, 0, 0, 10)
    const root = fresh.find((i) => !i.treeParent)!
    expect(fresh.find((i) => i.treeParent)!.treeParent).toBe(root.id)
    engine.select(['a'])
    engine.deleteSelection()
    expect(items().map((i) => i.id).sort()).toEqual(['b', 'r'])
  })
})
