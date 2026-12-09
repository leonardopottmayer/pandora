import { beforeAll, describe, expect, it, vi } from 'vitest'
import { registerBuiltins } from './builtins'
import { Engine } from './Engine'
import type { EngineHost } from './host'
import { textHeight } from './items/text/text'
import { richText, type BoardItem } from './model'
import { AUTO_MIN_SIZE, fitText, TextLayoutCache, type Measure } from './textLayout'

registerBuiltins()

/** Every character is half the font size wide. */
const measure: Measure = (text, font) => text.length * parseFloat(/(\d+(\.\d+)?)px/.exec(font)![1]) * 0.5
const options = { width: 168, height: 168, size: 18, family: 'sans', align: 'center' as const }

describe('sticky notes that fit their text (W1 D3)', () => {
  it('keeps the largest size for short text and shrinks long text, never below the minimum', () => {
    expect(fitText(richText('Hello'), options, measure).size).toBe(18)
    const long = fitText(richText('word '.repeat(60)), options, measure)
    expect(long.size).toBeLessThan(18)
    expect(long.size).toBeGreaterThanOrEqual(AUTO_MIN_SIZE)
    expect(fitText(richText('word '.repeat(2000)), options, measure).size).toBe(AUTO_MIN_SIZE)
  })
})

describe('free text (W1 D1)', () => {
  it('grows with its text and is one line high when empty', () => {
    const text = (t: string): BoardItem => ({ id: 't', type: 'text', x: 0, y: 0, w: 240, h: 10, rotation: 0, z: 1, style: { fontSize: 'm' }, text: richText(t) })
    const one = textHeight(text('a'), new TextLayoutCache(), measure, 'sans')
    expect(textHeight(text(''), new TextLayoutCache(), measure, 'sans')).toBe(one)
    expect(textHeight(text('a\nb\nc'), new TextLayoutCache(), measure, 'sans')).toBeGreaterThan(one * 2)
  })
})

describe('Engine W1', () => {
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

  function open(items: BoardItem[], board?: object) {
    const engine = new Engine(document.createElement('div'), host(), { version: 1, items, ...(board ? { board } : {}) })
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
    const get = (id: string) => engine.getDocument().items.find((i) => i.id === id)
    return { engine, drag, get }
  }

  it('keeps a locked item from moving, restyling and deleting until it is unlocked', () => {
    const { engine, drag, get } = open([sticky('a', { locked: true })])
    drag([50, 50], [250, 250])
    expect(get('a')).toMatchObject({ x: 0, y: 0 })
    engine.select(['a'])
    engine.setStyle('fill', 'red')
    engine.deleteSelection()
    expect(get('a')).toMatchObject({ style: { fill: 'yellow' } })
    engine.toggleLock()
    expect(get('a')!.locked).toBeUndefined()
    engine.deleteSelection()
    expect(get('a')).toBeUndefined()
  })

  it('leaves locked items out of a marquee', () => {
    const { engine, drag } = open([sticky('a', { locked: true }), sticky('b', { x: 200 })])
    drag([-20, -20], [400, 200])
    expect(engine.styledItems(true).map((i) => i.id)).toEqual(['b'])
  })

  it('pastes only the style keys each type offers, as one undo step', () => {
    const shape: BoardItem = { id: 's', type: 'shape', shape: 'basic.rectangle', x: 300, y: 0, w: 100, h: 100, rotation: 0, z: 2, style: { fill: 'red', stroke: 'blue', fillOpacity: 0.5, valign: 'top' }, text: [] }
    const { engine, get } = open([sticky('a'), shape])
    engine.select(['s'])
    engine.copyStyle()
    engine.select(['a'])
    engine.pasteStyle()
    expect(get('a')!.style).toEqual({ fill: 'red', fontSize: 'auto', fillOpacity: 0.5, valign: 'top' })
    engine.undo()
    expect(get('a')!.style).toEqual({ fill: 'yellow', fontSize: 'auto' })
  })

  it('swaps a connector’s ends', () => {
    const connector = { id: 'c', type: 'connector', z: 3, from: { item: 'a', anchor: 'auto' }, to: { x: 500, y: 500 } } as unknown as BoardItem
    const { engine, get } = open([sticky('a'), connector])
    engine.select(['c'])
    engine.swapEnds()
    expect(get('c')).toMatchObject({ from: { x: 500, y: 500 }, to: { item: 'a' } })
  })

  it('removes a free text item left empty and fits its height to its text', () => {
    const text: BoardItem = { id: 't', type: 'text', x: 0, y: 0, w: 240, h: 31, rotation: 0, z: 1, style: { fill: 'none', fontSize: 'm' }, text: richText('a') }
    const { engine, get } = open([text])
    engine.setText('t', richText('a\nb\nc'))
    expect(get('t')!.h).toBeGreaterThan(31 * 2)
    engine.setText('t', [])
    expect(get('t')).toBeUndefined()
  })

  it('keeps the background and the initial view in the document', () => {
    const { engine } = open([sticky('a')])
    engine.setBackground('blue')
    engine.setInitialView(true)
    expect(engine.getDocument().board).toMatchObject({ background: 'blue', view: { x: 0, y: 0 } })
    engine.setBackground('none')
    engine.setInitialView(false)
    expect(engine.getDocument().board).toBeUndefined()
  })

  it('sizes a frame from its corner and a sticky note around its center', () => {
    const frame: BoardItem = { id: 'f', type: 'frame', x: 0, y: 0, w: 800, h: 600, rotation: 0, z: 0, title: 'F', style: { fill: 'white' } }
    const { engine, get } = open([frame, sticky('a', { x: 1000 })])
    engine.select(['f'])
    engine.resizeSelection(1600, 900)
    expect(get('f')).toMatchObject({ x: 0, y: 0, w: 1600, h: 900 })
    engine.select(['a'])
    engine.resizeSelection(200, 200)
    expect(get('a')).toMatchObject({ x: 950, y: -50, w: 200, h: 200 })
  })
})
