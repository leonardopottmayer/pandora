import { beforeAll, describe, expect, it } from 'vitest'
import { registerBuiltins } from '../builtins'
import { Engine } from '../Engine'
import type { EngineHost } from '../host'
import { textLines } from '../items/drawText'
import { stickyType } from '../items/sticky/sticky'
import type { BoardItem } from '../model'
import { frameView, presentOrder } from '../present'
import type { DrawEnv } from '../registry'
import { drawItem } from '../renderer'
import { TextLayoutCache } from '../textLayout'
import { exportRegion, pngScale } from './export'
import { writePdf } from './pdf'
import { SvgContext } from './svgContext'

beforeAll(registerBuiltins)

const item = (id: string, type: string, fields: Partial<BoardItem> = {}): BoardItem => ({
  id, type, x: 0, y: 0, w: 200, h: 100, rotation: 0, z: 1, ...fields,
})
const words = (text: string) => [{ type: 'paragraph', content: [{ type: 'text', text }] }]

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

describe('export region', () => {
  it('adds the margin around the boxes', () => {
    expect(exportRegion([{ x: 0, y: 0, w: 100, h: 50 }, { x: 200, y: 100, w: 10, h: 10 }])).toEqual({ x: -40, y: -40, w: 290, h: 190 })
    expect(exportRegion([])).toBeNull()
  })

  it('caps the PNG at 8192 px on its longer side', () => {
    expect(pngScale({ x: 0, y: 0, w: 1000, h: 500 }, 4)).toBe(4)
    expect(pngScale({ x: 0, y: 0, w: 5000, h: 500 }, 4)).toBeCloseTo(8192 / 5000)
  })

  it('exports the board, the selected frame and the selection with what it holds', () => {
    const items = [
      item('f', 'frame', { w: 1000, h: 1000, z: 0, title: 'F' }),
      item('a', 'sticky', { parent: 'f', x: 100, y: 100 }),
      item('b', 'sticky', { x: 2000, y: 0 }),
    ]
    const engine = new Engine(document.createElement('div'), host(), { version: 1, items })
    expect(engine.exportSource('board', host())!.region).toEqual({ x: -40, y: -40, w: 2280, h: 1080 })
    engine.select(['a'])
    expect(engine.exportSource('frame', host())!.region).toEqual({ x: -40, y: -40, w: 1080, h: 1080 })
    engine.select(['f'])
    expect(engine.exportSource('selection', host())!.items.map((i) => i.id)).toEqual(['f', 'a'])
    engine.select(['b'])
    expect(engine.exportSource('frame', host())).toBeNull()
    engine.destroy()
  })
})

describe('SVG export', () => {
  const measure = (text: string) => text.length * 8
  const layout = new TextLayoutCache()
  const svgOf = (items: BoardItem[]) => {
    const ctx = new SvgContext(() => 'data:image/png;base64,AA')
    const env = {
      ctx: ctx as unknown as CanvasRenderingContext2D, host: host(), zoom: 1, dpr: 1, lod: false, layout, measure,
      images: { get: () => ({ width: 10, height: 10 }) },
    } satisfies DrawEnv
    items.forEach((i) => drawItem(i, env))
    return ctx.toSvg(500, 500)
  }

  it('writes every item type', () => {
    const svg = svgOf([
      item('f', 'frame', { title: 'Intro', style: { fill: 'white' } }),
      item('s', 'sticky', { text: words('Hello') }),
      item('h', 'shape', { shape: 'basic.ellipse', text: words('Oval') }),
      item('c', 'connector', { from: { x: 0, y: 0 }, to: { x: 100, y: 50 }, style: { endArrow: 'arrow' } }),
      item('i', 'image', { image: 'img' }),
      item('p', 'pen', { points: [0, 0, 0.5, 1, 1, 0] }),
      item('u', 'future-type'),
    ])
    expect(svg).toContain('>Intro</text>')
    expect(svg).toContain('>Hello</text>')
    expect(svg).toContain('>Oval</text>')
    expect(svg).toContain('<image href="data:image/png')
    expect(svg).toContain('clip-path')
    expect((svg.match(/<path/g) ?? []).length).toBeGreaterThanOrEqual(3)
    expect(svg.match(/<g/g)?.length).toBe(svg.match(/<\/g>/g)?.length)
  })

  it('breaks text on the same lines as the canvas', () => {
    const sticky = item('s', 'sticky', { w: 120, h: 200, text: words('one two three four five six seven') })
    const lines = textLines(sticky, stickyType.textBox(sticky)!, layout, measure, 'sans-serif')
    expect(lines.length).toBeGreaterThan(1)
    const texts = [...svgOf([sticky]).matchAll(/<text x="[^"]+" y="([^"]+)"/g)].map((m) => m[1])
    expect(new Set(texts).size).toBe(lines.length)
  })

  it('writes arcs, rotation and escapes text', () => {
    const ctx = new SvgContext(() => '')
    ctx.translate(10, 10)
    ctx.rotate(Math.PI / 2)
    ctx.beginPath()
    ctx.arc(0, 0, 5, 0, Math.PI * 2)
    ctx.fill()
    ctx.fillText('a < b & "c"', 0, 0)
    const svg = ctx.toSvg(20, 20)
    expect(svg).toContain('A5 5 0 0 1 -5 0A5 5 0 0 1 5 0')
    expect(svg).toContain('matrix(0 1 -1 0 10 10)')
    expect(svg).toContain('a &lt; b &amp; &quot;c&quot;')
  })
})

describe('PDF writer', () => {
  it('writes one page per picture, with right cross-reference offsets', () => {
    const jpeg = new Uint8Array([0xff, 0xd8, 0xff, 0xd9])
    const bytes = writePdf([
      { jpeg, width: 2, height: 1, pageWidth: 200, pageHeight: 100 },
      { jpeg, width: 1, height: 1, pageWidth: 50, pageHeight: 50 },
    ])
    const text = new TextDecoder('latin1').decode(bytes)
    expect(text.startsWith('%PDF-1.4')).toBe(true)
    expect(text.match(/\/Type \/Page /g)).toHaveLength(2)
    expect(text).toContain('/Count 2')
    const xref = Number(/startxref\n(\d+)/.exec(text)![1])
    expect(text.slice(xref, xref + 4)).toBe('xref')
    const offsets = [...text.slice(xref).matchAll(/^(\d{10}) 00000 n $/gm)].map((m) => Number(m[1]))
    expect(offsets).toHaveLength(8)
    offsets.forEach((offset, i) => expect(text.slice(offset).startsWith(`${i + 1} 0 obj`)).toBe(true))
  })
})

describe('present mode', () => {
  it('orders frames by order, then z, then the rest by position', () => {
    const frames = [
      item('late', 'frame', { y: 0, x: 900 }),
      item('second', 'frame', { order: 2 }),
      item('first-b', 'frame', { order: 1, z: 2 }),
      item('first-a', 'frame', { order: 1, z: 1 }),
      item('below', 'frame', { y: 500, x: 0 }),
      item('early', 'frame', { y: 10, x: 0 }),
    ]
    expect(presentOrder(frames).map((f) => f.id)).toEqual(['first-a', 'first-b', 'second', 'early', 'late', 'below'])
  })

  it('fits a frame to the screen at any zoom', () => {
    const view = frameView({ x: 0, y: 0, w: 160, h: 90 }, 1600, 900, 0)
    expect(view).toEqual({ zoom: 10, x: 0, y: 0 })
  })
})
