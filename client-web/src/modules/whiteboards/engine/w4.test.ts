import { beforeAll, describe, expect, it, vi } from 'vitest'
import { registerBuiltins } from './builtins'
import { Engine } from './Engine'
import { SvgContext } from './export/svgContext'
import type { EngineHost } from './host'
import { iconPath, provideIconSet, searchIcons } from './icons'
import type { BoardItem } from './model'
import type { DrawEnv } from './registry'
import { stylesOf } from './registry'
import { drawItem } from './renderer'
import { TextLayoutCache } from './textLayout'

registerBuiltins()

const SERVER = 'M4 2h16v8H4Z'
const PG = 'M0 0h24v24H0Z'

beforeAll(() => {
  provideIconSet('lucide', { server: SERVER })
  provideIconSet('simple', { postgresql: [PG, '4169E1', 'PostgreSQL'], github: [PG, '181717', 'GitHub'] })
  globalThis.Path2D ??= class {
    d: string
    constructor(d: string) {
      this.d = d
    }
  } as never
})

const icon = (name: string, fields: Partial<BoardItem> = {}): BoardItem => ({
  id: 'i', type: 'icon', x: 0, y: 0, w: 48, h: 48, rotation: 0, z: 1, icon: name, text: [], ...fields,
})

/** A context that records the colors it fills and strokes with. */
function recorder() {
  const calls: { op: string; color: string; path?: unknown }[] = []
  const ctx = new Proxy({ fillStyle: '', strokeStyle: '' } as Record<string, unknown>, {
    get(target, key) {
      if (key === 'fill' || key === 'stroke')
        return (path?: unknown) => calls.push({ op: key, color: String(target[key === 'fill' ? 'fillStyle' : 'strokeStyle']), path })
      if (key === 'measureText') return () => ({ width: 10 })
      return key in target ? target[key as string] : () => {}
    },
    set: (target, key, value) => ((target[key as string] = value), true),
  })
  return { ctx: ctx as unknown as CanvasRenderingContext2D, calls }
}

const env = (ctx: CanvasRenderingContext2D, canvas = '#f7f7f5'): DrawEnv => ({
  ctx,
  host: { color: (name: string) => ({ canvas, black: '#e8e8e8', muted: '#8c8c8c' })[name] ?? name } as never,
  zoom: 1, dpr: 1, images: { get: () => null }, lod: false, layout: new TextLayoutCache(), measure: (t) => t.length * 7,
})

describe('icon sets (W4 D3)', () => {
  it('gives a loaded icon its path, and missing for a name the set lacks', () => {
    expect(iconPath('lucide:server')).toEqual({ d: SERVER, logo: false })
    expect(iconPath('simple:postgresql')).toEqual({ d: PG, logo: true })
    expect(iconPath('lucide:gone')).toBe('missing')
    expect(iconPath('other:x')).toBe('missing')
  })

  it('searches names and logo titles', () => {
    expect(searchIcons('postgre').map((e) => e.icon)).toEqual(['simple:postgresql'])
    expect(searchIcons('serv').map((e) => e.icon)).toEqual(['lucide:server'])
    expect(searchIcons('')).toHaveLength(3)
  })
})

describe('the icon item (W4 D1, D4)', () => {
  it('strokes a general icon and fills a logo, in their own colors', () => {
    const general = recorder()
    drawItem(icon('lucide:server', { style: { stroke: '#ff0000' } }), env(general.ctx))
    expect(general.calls).toEqual([{ op: 'stroke', color: '#ff0000', path: expect.anything() }])

    const logo = recorder()
    drawItem(icon('simple:postgresql', { style: { fill: '#4169E1' } }), env(logo.ctx))
    expect(logo.calls).toEqual([{ op: 'fill', color: '#4169E1', path: expect.anything() }])
  })

  it('draws a logo as dark as a dark board in the ink instead', () => {
    const dark = recorder()
    drawItem(icon('simple:github', { style: { fill: '#181717' } }), env(dark.ctx, '#161616'))
    expect(dark.calls[0].color).toBe('#e8e8e8')
  })

  it('offers the stroke for a general icon and the fill for a logo', () => {
    expect(stylesOf(icon('lucide:server'))).toContain('stroke')
    expect(stylesOf(icon('lucide:server'))).not.toContain('fill')
    expect(stylesOf(icon('simple:postgresql'))).toContain('fill')
    expect(stylesOf(icon('simple:postgresql'))).not.toContain('stroke')
  })

  it('exports its paths into the SVG, scaled to its box', () => {
    const svg = new SvgContext(() => '')
    drawItem(icon('simple:postgresql', { w: 48, h: 48, style: { fill: '#4169E1' } }), env(svg as unknown as CanvasRenderingContext2D))
    const out = svg.toSvg(100, 100)
    expect(out).toContain(`d="${PG}"`)
    expect(out).toContain('fill="#4169E1"')
    expect(out).toContain('matrix(2 0 0 2 0 0)')
  })
})

describe('Engine W4', () => {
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
    color: () => '#ffffff', fontFamily: 'sans-serif', onChange: () => {}, onStateChange: () => {}, onEditText: () => {},
    onEditTitle: () => {}, onShortcuts: () => {}, onFind: () => {}, onMissingItem: () => {}, text: () => '', openLink: () => {}, image: () => new Promise(() => {}), uploadImage: async () => null,
  })

  it('places an icon with the icon tool, a logo with its brand color stored', () => {
    const container = document.createElement('div')
    const engine = new Engine(container, host(), { version: 1, items: [] })
    engine.setTool('icon', 'simple:postgresql')
    const down = (type: string) =>
      container.dispatchEvent(Object.assign(new MouseEvent(type, { clientX: 100, clientY: 100, button: 0, bubbles: true }), { pointerId: 1 }))
    down('pointerdown')
    down('pointerup')
    const [placed] = engine.getDocument().items
    expect(placed).toMatchObject({ type: 'icon', icon: 'simple:postgresql', w: 64, h: 64, style: { fill: '#4169E1' } })
    engine.setTool('icon', 'lucide:server')
    down('pointerdown')
    down('pointerup')
    expect(engine.getDocument().items[1]).toMatchObject({ icon: 'lucide:server', style: { stroke: 'black' } })
    engine.destroy()
  })
})
