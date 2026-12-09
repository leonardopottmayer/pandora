import { beforeAll, describe, expect, it, vi } from 'vitest'
import { registerBuiltins } from './builtins'
import { Engine } from './Engine'
import type { EngineHost, EngineState } from './host'
import { richText, type BoardDocument, type BoardItem } from './model'
import { findMatches, flatten, folded, readingOrder } from './order'
import { ItemStore } from './store'
import { buildBackup, readBackup, remapImages } from '../services/backup'

registerBuiltins()

const box = (id: string, x: number, y: number, fields: Partial<BoardItem> = {}): BoardItem => ({
  id, type: 'shape', shape: 'basic.rectangle', x, y, w: 100, h: 60, rotation: 0, z: 1, style: { fill: 'white', stroke: 'gray' }, text: [], ...fields,
})
const frame = (id: string, x: number, y: number, fields: Partial<BoardItem> = {}): BoardItem =>
  ({ id, type: 'frame', x, y, w: 400, h: 300, rotation: 0, z: 0, title: id, style: { fill: 'white' }, ...fields })
const line = (id: string, from: string, to: string): BoardItem =>
  ({ id, type: 'connector', x: 0, y: 0, w: 1, h: 1, rotation: 0, z: 5, from: { item: from, anchor: 'auto' }, to: { item: to, anchor: 'auto' }, routing: 'straight', style: {} })

describe('reading order and find (W5 D1, D4)', () => {
  // Frame 2 presents first; inside frames and outside, top to bottom, then left to right.
  const items = [
    frame('f1', 0, 0, { order: 2 }),
    frame('f2', 1000, 0, { order: 1 }),
    box('a', 200, 100, { parent: 'f1', text: richText('Café com leite') }),
    box('b', 20, 100, { parent: 'f1' }),
    box('c', 1100, 50, { parent: 'f2', text: richText('Order service') }),
    box('d', 0, 800, { text: richText('Outside') }),
    line('l', 'b', 'a'),
  ]
  const store = new ItemStore(items)

  it('lists frames in presenting order, then the rest, a connector under its start', () => {
    const order = readingOrder(store)
    expect(order.map((n) => n.item.id)).toEqual(['f2', 'f1', 'd'])
    expect(order[1].children.map((n) => n.item.id)).toEqual(['b', 'a'])
    expect(order[1].children[0].children.map((n) => n.item.id)).toEqual(['l'])
    expect(flatten(order).map((i) => i.id)).toEqual(['f2', 'c', 'f1', 'b', 'l', 'a', 'd'])
  })

  it('finds text with case and accents left out, in reading order, leaving items out when asked', () => {
    expect(folded('Café')).toBe('cafe')
    expect(findMatches(store, 'CAFE', () => true).map((i) => i.id)).toEqual(['a'])
    expect(findMatches(store, 'e', () => true).map((i) => i.id)).toEqual(['c', 'a', 'd'])
    expect(findMatches(store, 'e', (i) => i.id !== 'c').map((i) => i.id)).toEqual(['a', 'd'])
    expect(findMatches(store, '  ', () => true)).toEqual([])
  })

  it('finds frame titles and connector labels', () => {
    const s = new ItemStore([frame('f', 0, 0, { title: 'Checkout' }), box('x', 10, 10), box('y', 300, 10), { ...line('l', 'x', 'y'), label: richText('pays') }])
    expect(findMatches(s, 'checkout', () => true).map((i) => i.id)).toEqual(['f'])
    expect(findMatches(s, 'pays', () => true).map((i) => i.id)).toEqual(['l'])
  })
})

describe('Engine W5', () => {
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

  function open(initial: BoardItem[], board?: object) {
    const calls = { links: [] as string[], missing: 0, find: 0 }
    let state: EngineState | null = null
    const host: EngineHost = {
      color: () => '#ffffff', fontFamily: 'sans-serif', onChange: () => {}, onStateChange: (s) => (state = s),
      onEditText: () => {}, onEditTitle: () => {}, onShortcuts: () => {}, image: () => new Promise(() => {}), uploadImage: async () => null,
      openLink: (href) => calls.links.push(href), onFind: () => calls.find++, onMissingItem: () => calls.missing++, text: () => '',
    }
    const doc: BoardDocument = { version: 1, items: initial, ...(board ? { board } : {}) }
    const engine = new Engine(document.createElement('div'), host, doc)
    Object.assign((engine as unknown as { view: object }).view, { x: 0, y: 0, zoom: 1 })
    const el = (engine as unknown as { container: HTMLElement }).container
    const fire = (type: string, x: number, y: number, init: MouseEventInit = {}) =>
      el.dispatchEvent(Object.assign(new MouseEvent(type, { clientX: x, clientY: y, button: 0, bubbles: true, ...init }), { pointerId: 1 }))
    const click = (x: number, y: number, init: MouseEventInit = {}) => {
      fire('pointerdown', x, y, init)
      fire('pointerup', x, y, init)
    }
    const key = (k: string, init: KeyboardEventInit = {}) => el.dispatchEvent(new KeyboardEvent('keydown', { key: k, bubbles: true, ...init }))
    const get = (id: string) => engine.getDocument().items.find((i) => i.id === id)
    return { engine, click, key, get, calls, state: () => state! }
  }

  const layered = [box('a', 0, 0), box('b', 200, 0, { layer: 'notes' }), line('l', 'a', 'b')]
  const layers = { layers: [{ id: 'base' }, { id: 'notes', name: 'Notes', hidden: true }] }

  it('a hidden layer is not hit, selected by Ctrl+A, found or exported, and takes its connectors with it', () => {
    const { engine, click, key, state } = open(layered, layers)
    click(250, 30)
    expect(state().selection).toEqual([])
    key('a', { ctrlKey: true })
    expect(state().selection).toEqual(['a'])
    expect(engine.find('')).toEqual([])
    const source = engine.exportSource('board', engine as unknown as EngineHost)!
    expect(source.items.map((i) => i.id)).toEqual(['a'])
    expect(engine.readingOrder().hidden.map((n) => n.item.id)).toEqual(['b', 'l'])
  })

  it('a locked layer keeps its items from moving; showing the layer again brings them back', () => {
    const { engine, get } = open(layered, { layers: [{ id: 'base' }, { id: 'notes', name: 'Notes', locked: true }] })
    engine.select(['b'])
    engine.deleteSelection()
    expect(get('b')).toBeDefined()
    engine.setLayers([{ id: 'base' }, { id: 'notes', name: 'Notes', hidden: true }])
    expect(engine.exportSource('board', engine as unknown as EngineHost)!.items.map((i) => i.id)).toEqual(['a'])
    engine.setLayers([{ id: 'base' }, { id: 'notes', name: 'Notes' }])
    expect(engine.exportSource('board', engine as unknown as EngineHost)!.items.map((i) => i.id).sort()).toEqual(['a', 'b', 'l'])
  })

  it('new items go to the active layer; deleting a layer takes its items to the base', () => {
    const { engine, get, state } = open([box('a', 0, 0)], { layers: [{ id: 'base' }, { id: 'notes', name: 'Notes' }] })
    engine.setActiveLayer('notes')
    expect(state().activeLayer).toBe('notes')
    engine.setTool('sticky')
    const el = (engine as unknown as { container: HTMLElement }).container
    el.dispatchEvent(Object.assign(new MouseEvent('pointerdown', { clientX: 500, clientY: 500, button: 0, bubbles: true }), { pointerId: 1 }))
    el.dispatchEvent(Object.assign(new MouseEvent('pointerup', { clientX: 500, clientY: 500, button: 0, bubbles: true }), { pointerId: 1 }))
    const sticky = engine.getDocument().items.find((i) => i.type === 'sticky')!
    expect(sticky.layer).toBe('notes')
    engine.select(['a'])
    engine.moveToLayer('notes')
    expect(get('a')!.layer).toBe('notes')
    engine.setLayers([{ id: 'base' }])
    expect(get('a')!.layer).toBeUndefined()
    expect(engine.getDocument().board).toBeUndefined()
  })

  it('a link mark follows an item link, Alt+Left goes back, a missing item is reported', () => {
    const { click, key, calls, state } = open([box('a', 0, 0, { link: 'item:b' }), box('b', 3000, 3000), box('c', 0, 200, { link: 'item:gone', w: 100 })])
    // The mark sits 12 px in from a's top-right corner.
    click(88, 12)
    expect(state().selection).toEqual(['b'])
    expect(state().canGoBack).toBe(true)
    key('ArrowLeft', { altKey: true })
    expect(state().canGoBack).toBe(false)
    click(88, 212)
    expect(calls.missing).toBe(1)
  })

  it('Ctrl+click opens a URL link through the host; Link to item takes the next item clicked', () => {
    const { engine, click, key, get, calls, state } = open([box('a', 0, 0, { link: 'https://example.com' }), box('b', 300, 0)])
    click(30, 30, { ctrlKey: true })
    expect(calls.links).toEqual(['https://example.com'])
    engine.select(['b'])
    engine.pickLinkTarget()
    expect(state().linking).toBe(true)
    click(30, 30)
    expect(get('b')!.link).toBe('item:a')
    expect(state().linking).toBe(false)
    engine.setLink('')
    expect(get('b')!.link).toBeUndefined()
    key('f', { ctrlKey: true })
    expect(calls.find).toBe(1)
  })

  it('a find match under a collapsed node opens its branch', () => {
    const { engine, get } = open([box('r', 0, 0, { collapsed: true, treeLayout: 'right' }), box('k', 180, 0, { treeParent: 'r', text: richText('Hidden child') })])
    const [match] = engine.find('hidden')
    expect(match).toBe('k')
    engine.showFound(match)
    expect(get('r')!.collapsed).toBeUndefined()
  })
})

describe('board backup (W5 D5)', () => {
  const doc: BoardDocument = { version: 1, items: [{ id: 'i', type: 'image', x: 0, y: 0, w: 10, h: 10, rotation: 0, z: 1, image: 'old', name: 'cat.png' }] }

  it('writes the images inside and reads them back, the ids mapped on import', async () => {
    const file = await buildBackup('Board', doc, new Map([['old', new Blob([new Uint8Array([1, 2, 3])], { type: 'image/png' })]]))
    const backup = readBackup(await file.text())
    expect(backup).toMatchObject({ format: 'pandora-board', version: 1, title: 'Board', images: [{ id: 'old', name: 'cat.png', type: 'image/png', data: 'AQID' }] })
    expect(remapImages(backup.document, new Map([['old', 'new']])).items[0].image).toBe('new')
  })

  it('refuses broken JSON, other files and newer versions', () => {
    expect(() => readBackup('{')).toThrow('format')
    expect(() => readBackup('{"version":1,"items":[]}')).toThrow('format')
    expect(() => readBackup(JSON.stringify({ format: 'pandora-board', version: 2, document: { items: [] } }))).toThrow('version')
  })
})
