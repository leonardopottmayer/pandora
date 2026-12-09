import { beforeAll, describe, expect, it } from 'vitest'
import catalogJson from '../../../../../../backend/src/Modules/Whiteboards/Pottmayer.Pandora.Modules.Whiteboards.Domain/Shapes/shapes.json?raw'
import { registerBuiltins } from '../builtins'
import { SvgContext } from '../export/svgContext'
import type { BoardItem } from '../model'
import { itemType, shapeLibraries, shapeOf, shapesOf, type DrawEnv } from '../registry'
import { drawItem } from '../renderer'
import { TextLayoutCache } from '../textLayout'
import { dividerAt, laneEdges, movedDivider, titleAt } from '../items/swimlane/swimlane'

beforeAll(registerBuiltins)

interface Entry {
  name: string
  w: number
  h: number
  sections?: string[]
  fill?: string
  stroke?: string
  child?: string
}
const catalog: Entry[] = JSON.parse(catalogJson)
const all = () => shapeLibraries().flatMap(shapesOf)

describe('shape libraries (spec Q7)', () => {
  it('registers exactly the backend catalog, with its sizes, colors and sections', () => {
    expect(all().map((s) => s.name).sort()).toEqual(catalog.map((e) => e.name).sort())
    for (const e of catalog) {
      const s = shapeOf(e.name)!
      expect(s.defaultSize ?? { w: 160, h: 100 }, e.name).toEqual({ w: e.w, h: e.h })
      expect(s.style?.fill, e.name).toBe(e.fill)
      expect(s.style?.stroke, e.name).toBe(e.stroke)
      expect(s.sections?.map((x) => x.key) ?? [], e.name).toEqual(e.sections ?? [])
      expect(s.child, e.name).toBe(e.child)
    }
  })

  it('holds its center and not a point well outside it', () => {
    for (const s of all()) {
      const { w, h } = s.defaultSize ?? { w: 160, h: 100 }
      // A frame-like shape (the BPMN group) is grabbed by its border only.
      if (!(s.name === 'bpmn.group')) expect(s.contains(w, h, w / 2, h / 2), s.name).toBe(true)
      expect(s.contains(w, h, -10, -10), s.name).toBe(false)
      expect(s.contains(w, h, w + 10, h / 2), s.name).toBe(false)
    }
  })

  it('puts its anchors on its edge: just inside is in, just outside is out', () => {
    const toward = (p: { x: number; y: number }, c: { x: number; y: number }, k: number) => {
      const d = Math.hypot(c.x - p.x, c.y - p.y) || 1
      return { x: p.x + ((c.x - p.x) / d) * k, y: p.y + ((c.y - p.y) / d) * k }
    }
    for (const s of all()) {
      if (!s.anchors || s.open) continue
      const { w, h } = s.defaultSize ?? { w: 160, h: 100 }
      const c = { x: w / 2, y: h / 2 }
      for (const [side, p] of Object.entries(s.anchors(w, h))) {
        const inside = toward(p, c, 2)
        const outside = toward(p, c, -2)
        expect(s.contains(w, h, inside.x, inside.y), `${s.name} ${side}`).toBe(true)
        expect(s.contains(w, h, outside.x, outside.y), `${s.name} ${side}`).toBe(false)
      }
    }
  })

  it('lays its sections inside it, under the main text, without overlapping', () => {
    for (const s of all().filter((x) => x.sections)) {
      const { w, h } = s.defaultSize!
      const main = s.textBox(w, h)
      const boxes = s.sections!.map((x) => x.box(w, h))
      boxes.forEach((b, i) => {
        expect(b.x >= 0 && b.y >= 0 && b.x + b.w <= w && b.y + b.h <= h, s.name).toBe(true)
        expect(b.y >= main.y + main.h - 0.01, s.name).toBe(true)
        if (i) expect(b.y >= boxes[i - 1].y + boxes[i - 1].h, s.name).toBe(true)
      })
    }
  })
})

describe('swimlane (spec Q7 D2)', () => {
  const pool = (fields: Partial<BoardItem> = {}): BoardItem => ({
    id: 'p', type: 'swimlane', x: 0, y: 0, w: 1000, h: 600, rotation: 0, z: 1,
    lanes: [{ title: 'A', size: 1 }, { title: 'B', size: 2 }], direction: 'horizontal', ...fields,
  })

  it('splits by relative sizes, rows or columns', () => {
    expect(laneEdges(pool())).toEqual([0, 200, 600])
    expect(laneEdges(pool({ direction: 'vertical' }))).toEqual([0, 1000 / 3, 1000])
  })

  it('finds titles and the line between lanes, and moves it within bounds', () => {
    const p = pool()
    expect(titleAt(p, { x: 10, y: 300 })).toBe(-1)
    expect(titleAt(p, { x: 60, y: 300 })).toBe(1)
    expect(titleAt(p, { x: 500, y: 300 })).toBeNull()
    expect(dividerAt(p, { x: 500, y: 203 }, 5)).toBe(0)
    expect(dividerAt(p, { x: 500, y: 300 }, 5)).toBeNull()
    expect(movedDivider(p, 0, 300).map((l) => l.size)).toEqual([300, 300])
    expect(movedDivider(p, 0, 5).map((l) => l.size)).toEqual([40, 560])
  })

  it('is grabbed by its titles and border, not inside its lanes', () => {
    const p = pool()
    const type = itemType('swimlane')
    expect(type.hitTest(p, { x: 20, y: 300 }, 4)).toBe(true)
    expect(type.hitTest(p, { x: 999, y: 300 }, 4)).toBe(true)
    expect(type.hitTest(p, { x: 500, y: 300 }, 4)).toBe(false)
  })
})

describe('library shapes and heads in the SVG export', () => {
  const host = { color: () => '#ffffff', fontFamily: 'sans-serif' }
  const svgOf = (items: BoardItem[]) => {
    const ctx = new SvgContext(() => '')
    const env = {
      ctx: ctx as unknown as CanvasRenderingContext2D, host: host as never, zoom: 1, dpr: 1, lod: false,
      layout: new TextLayoutCache(), measure: (t: string) => t.length * 8, images: { get: () => null },
    } satisfies DrawEnv
    items.forEach((i) => drawItem(i, env))
    return ctx.toSvg(800, 800)
  }
  const words = (text: string) => [{ type: 'paragraph', content: [{ type: 'text', text }] }]

  it('draws every library shape, sections included, and every connector end', () => {
    const shapes = all().map((s, i): BoardItem => ({
      id: `s${i}`, type: 'shape', shape: s.name, x: 0, y: 0, w: 200, h: 160, rotation: 0, z: 1, text: words('Main'),
      sections: Object.fromEntries((s.sections ?? []).map((x) => [x.key, words(`sec-${x.key}`)])),
    }))
    const heads = ['triangle-open', 'circle-open', 'diamond-open', 'er-one', 'er-zero-one', 'er-many', 'er-one-many', 'er-zero-many']
    const connectors = heads.map((head, i): BoardItem => ({
      id: `c${i}`, type: 'connector', x: 0, y: 0, w: 0, h: 0, rotation: 0, z: 2,
      from: { x: 0, y: i * 20 }, to: { x: 200, y: i * 20 }, style: { startArrow: head, endArrow: head },
    } as unknown as BoardItem))
    const svg = svgOf([...shapes, ...connectors])
    expect(svg).toContain('>sec-attributes</text>')
    expect(svg).toContain('>sec-methods</text>')
    expect(svg).toContain('>sec-role</text>')
    expect(svg.match(/<g/g)?.length).toBe(svg.match(/<\/g>/g)?.length)
    expect(svg).not.toContain('NaN')
  })
})
