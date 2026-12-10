import { beforeAll, describe, expect, it, vi } from 'vitest'
import { Engine } from './Engine'
import type { EngineHost } from './host'
import { richText, type BoardDocument, type BoardItem } from './model'

const sticky = (id: string, x: number, text: string): BoardItem =>
  ({ id, type: 'sticky', x, y: 0, w: 200, h: 200, rotation: 0, z: 1, style: { fill: 'yellow' }, text: richText(text) }) as BoardItem

describe('read-only engine (W8 D4)', () => {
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

  function open(readOnly: boolean) {
    const calls = { changes: 0, edits: 0, finds: 0, selection: [] as string[] }
    const host: EngineHost = {
      color: () => '#ffffff', fontFamily: 'sans-serif', onChange: () => calls.changes++, onStateChange: (s) => (calls.selection = s.selection),
      onEditText: () => calls.edits++, onEditTitle: () => {}, onShortcuts: () => {},
      image: () => new Promise(() => {}), uploadImage: async () => null, openLink: () => {}, onFind: () => calls.finds++, onMissingItem: () => {}, text: () => '',
    }
    const doc: BoardDocument = { version: 1, items: [sticky('a', 0, 'Plan'), sticky('b', 400, 'Ship')] }
    const engine = new Engine(document.createElement('div'), host, doc, { readOnly })
    Object.assign((engine as unknown as { view: object }).view, { x: 0, y: 0, zoom: 1 })
    const el = (engine as unknown as { container: HTMLElement }).container
    const fire = (type: string, x: number, y: number) =>
      el.dispatchEvent(Object.assign(new MouseEvent(type, { clientX: x, clientY: y, button: 0, bubbles: true }), { pointerId: 1 }))
    const key = (k: string, mod = false) => el.dispatchEvent(new KeyboardEvent('keydown', { key: k, ctrlKey: mod, bubbles: true }))
    const drag = (from: number, to: number) => {
      fire('pointerdown', from, 100)
      fire('pointermove', to, 100)
      fire('pointerup', to, 100)
    }
    const x = (id: string) => engine.getDocument().items.find((i) => i.id === id)!.x
    return { engine, calls, fire, key, drag, x }
  }

  it('drags the view, not the item, and opens no editor', () => {
    const { engine, calls, fire, drag, x } = open(true)
    drag(100, 160)
    expect(x('a')).toBe(0)
    expect((engine as unknown as { view: { x: number } }).view.x).not.toBe(0)
    fire('dblclick', 100, 100)
    expect(calls.edits).toBe(0)
    expect(calls.changes).toBe(0)
  })

  it('ignores the keys that change the board but keeps select all and find', () => {
    const { engine, calls, key } = open(true)
    key('a', true)
    expect(calls.selection).toHaveLength(2)
    key('Delete')
    key('d', true)
    expect(engine.getDocument().items).toHaveLength(2)
    key('f', true)
    expect(calls.finds).toBe(1)
    expect(engine.find('ship')).toEqual(['b'])
  })

  it('an editable engine still moves the item it is dragged on', () => {
    const { drag, x } = open(false)
    drag(100, 160)
    expect(x('a')).toBe(60)
  })
})
