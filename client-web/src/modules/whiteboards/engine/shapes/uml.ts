import { registerShape, type ShapeDefinition } from '../registry'
import { circle, compartments, ellipse, HEADER, inBox, line, pad, polygon, rectangle, rounded, under } from './common'

const lib = 'uml'

/** A compartment shape whose header carries a keyword (`«interface»`) over its name. */
function keyword(word: string, key: string) {
  const parts = compartments([key], HEADER + 14)
  return {
    ...rectangle,
    textBox: (w: number, h: number) => ({ ...parts.textBox(w, h), y: 14, h: Math.max(1, parts.textBox(w, h).h - 14) }),
    sections: parts.sections,
    decorate(ctx: CanvasRenderingContext2D, w: number, h: number, family: string, lines?: Record<string, number>) {
      parts.dividers(ctx, w, h, lines)
      ctx.font = `italic 12px ${family}`
      ctx.textAlign = 'center'
      ctx.textBaseline = 'top'
      ctx.fillText(word, w / 2, 5)
    },
  }
}

const cls = compartments(['attributes', 'methods'])
const FOLD = 16

/** The UML library: class, component, use case and state diagram shapes. */
export const UML_SHAPES: ShapeDefinition[] = [
  {
    name: `${lib}.class`,
    library: lib,
    defaultSize: { w: 200, h: 160 },
    ...rectangle,
    textBox: cls.textBox,
    sections: cls.sections,
    decorate: (ctx, w, h, _family, lines) => cls.dividers(ctx, w, h, lines),
  },
  { name: `${lib}.interface`, library: lib, defaultSize: { w: 200, h: 130 }, ...keyword('«interface»', 'methods') },
  { name: `${lib}.enum`, library: lib, defaultSize: { w: 180, h: 130 }, ...keyword('«enumeration»', 'values') },
  {
    name: `${lib}.note`,
    library: lib,
    defaultSize: { w: 160, h: 100 },
    style: { fill: 'yellow' },
    ...polygon((w, h) => [[0, 0], [w - FOLD, 0], [w, FOLD], [w, h], [0, h]]),
    decorate: (ctx, w) => line(ctx, [w - FOLD, 0], [w - FOLD, FOLD], [w, FOLD]),
    textBox: (w, h) => ({ x: 8, y: 8, w: Math.max(1, w - 16 - FOLD / 2), h: Math.max(1, h - 16) }),
  },
  {
    name: `${lib}.package`,
    library: lib,
    defaultSize: { w: 200, h: 140 },
    ...polygon((w, h) => [[0, 0], [w * 0.4, 0], [w * 0.4, 16], [w, 16], [w, h], [0, h]]),
    decorate: (ctx, w) => line(ctx, [0, 16], [w * 0.4, 16]),
    textBox: (w, h) => ({ x: 8, y: 20, w: Math.max(1, w - 16), h: Math.max(1, h - 28) }),
  },
  {
    name: `${lib}.component`,
    library: lib,
    defaultSize: { w: 180, h: 90 },
    ...rectangle,
    // The component icon in the top right corner.
    decorate(ctx, w) {
      ctx.lineWidth = 1.5
      ctx.strokeRect(w - 28, 8, 18, 14)
      ctx.strokeRect(w - 32, 10, 8, 3)
      ctx.strokeRect(w - 32, 16, 8, 3)
    },
    textBox: (w, h) => ({ x: 8, y: 8, w: Math.max(1, w - 44), h: Math.max(1, h - 16) }),
  },
  {
    name: `${lib}.actor`,
    library: lib,
    defaultSize: { w: 60, h: 110 },
    open: true,
    // The stick figure itself is the outline.
    outline(p, w, h) {
      const r = Math.min(w * 0.2, h * 0.12)
      const cx = w / 2
      p.moveTo(cx + r, r)
      p.arc(cx, r, r, 0, Math.PI * 2)
      p.moveTo(cx, r * 2)
      p.lineTo(cx, h * 0.62)
      p.moveTo(w * 0.05, h * 0.36)
      p.lineTo(w * 0.95, h * 0.36)
      p.moveTo(cx, h * 0.62)
      p.lineTo(w * 0.1, h)
      p.moveTo(cx, h * 0.62)
      p.lineTo(w * 0.9, h)
    },
    contains: inBox,
    textBox: under,
  },
  { name: `${lib}.use-case`, library: lib, defaultSize: { w: 160, h: 80 }, ...ellipse, textBox: (w, h) => pad(w, h, 0.15, 0.15) },
  { name: `${lib}.state`, library: lib, defaultSize: { w: 160, h: 80 }, ...rounded(16), textBox: (w, h) => pad(w, h, 0.08, 0.1) },
  {
    name: `${lib}.initial`,
    library: lib,
    defaultSize: { w: 30, h: 30 },
    style: { fill: 'black', stroke: 'black' },
    ...ellipse,
    textBox: under,
  },
  {
    name: `${lib}.final`,
    library: lib,
    defaultSize: { w: 34, h: 34 },
    style: { stroke: 'black' },
    ...ellipse,
    decorate: (ctx, w, h) => circle(ctx, w / 2, h / 2, Math.min(w, h) * 0.3, true),
    textBox: under,
  },
  {
    name: `${lib}.bar`,
    library: lib,
    defaultSize: { w: 120, h: 10 },
    style: { fill: 'black', stroke: 'black' },
    ...rectangle,
    textBox: (w) => ({ x: 0, y: -30, w, h: 26 }),
  },
  { name: `${lib}.object`, library: lib, defaultSize: { w: 160, h: 70 }, ...rectangle, textBox: (w, h) => pad(w, h, 0.06, 0.1) },
  { name: `${lib}.action`, library: lib, defaultSize: { w: 160, h: 70 }, ...rounded(20), textBox: (w, h) => pad(w, h, 0.08, 0.1) },
  {
    name: `${lib}.flow-final`,
    library: lib,
    defaultSize: { w: 34, h: 34 },
    style: { stroke: 'black' },
    ...ellipse,
    decorate(ctx, w, h) {
      const k = Math.SQRT1_2 / 2
      line(ctx, [w * (0.5 - k), h * (0.5 - k)], [w * (0.5 + k), h * (0.5 + k)])
      line(ctx, [w * (0.5 + k), h * (0.5 - k)], [w * (0.5 - k), h * (0.5 + k)])
    },
    textBox: under,
  },
  {
    name: `${lib}.send-signal`,
    library: lib,
    defaultSize: { w: 160, h: 70 },
    ...polygon((w, h) => [[0, 0], [w - Math.min(30, w / 4), 0], [w, h / 2], [w - Math.min(30, w / 4), h], [0, h]]),
    textBox: (w, h) => ({ x: 8, y: h * 0.1, w: Math.max(1, w - Math.min(30, w / 4) - 12), h: h * 0.8 }),
  },
  {
    name: `${lib}.accept-event`,
    library: lib,
    defaultSize: { w: 160, h: 70 },
    ...polygon((w, h) => [[0, 0], [w, 0], [w, h], [0, h], [Math.min(30, w / 4), h / 2]]),
    textBox: (w, h) => ({ x: Math.min(30, w / 4) + 4, y: h * 0.1, w: Math.max(1, w - Math.min(30, w / 4) - 12), h: h * 0.8 }),
  },
  {
    name: `${lib}.time-event`,
    library: lib,
    defaultSize: { w: 40, h: 50 },
    ...polygon((w, h) => [[0, 0], [w, 0], [0, h], [w, h]]),
    textBox: under,
  },
  {
    name: `${lib}.node`,
    library: lib,
    defaultSize: { w: 200, h: 120 },
    // A box seen in 3D: the front face plus the top and right sides.
    ...polygon((w, h) => {
      const d = Math.min(16, w / 6, h / 6)
      return [[0, d], [d, 0], [w, 0], [w, h - d], [w - d, h], [0, h]]
    }),
    decorate(ctx, w, h) {
      const d = Math.min(16, w / 6, h / 6)
      line(ctx, [0, d], [w - d, d], [w - d, h])
      line(ctx, [w - d, d], [w, 0])
    },
    textBox: (w, h) => {
      const d = Math.min(16, w / 6, h / 6)
      return { x: 8, y: d + 6, w: Math.max(1, w - d - 16), h: Math.max(1, h - d - 12) }
    },
  },
  {
    name: `${lib}.artifact`,
    library: lib,
    defaultSize: { w: 160, h: 80 },
    ...rectangle,
    // The document icon in the top right corner.
    decorate(ctx, w) {
      ctx.lineWidth = 1.5
      line(ctx, [w - 26, 8], [w - 16, 8], [w - 10, 14], [w - 10, 26], [w - 26, 26], [w - 26, 8])
      line(ctx, [w - 16, 8], [w - 16, 14], [w - 10, 14])
    },
    textBox: (w, h) => ({ x: 8, y: 8, w: Math.max(1, w - 44), h: Math.max(1, h - 16) }),
  },
  {
    name: `${lib}.provided-interface`,
    library: lib,
    defaultSize: { w: 30, h: 30 },
    ...ellipse,
    textBox: under,
  },
  {
    name: `${lib}.required-interface`,
    library: lib,
    defaultSize: { w: 30, h: 40 },
    open: true,
    outline: (p, w, h) => p.ellipse(w / 2, h / 2, w / 2, h / 2, 0, -Math.PI / 2, Math.PI / 2, true),
    contains: inBox,
    textBox: under,
  },
  {
    name: `${lib}.frame`,
    library: lib,
    defaultSize: { w: 320, h: 220 },
    open: true,
    outline: (p, w, h) => p.rect(0, 0, w, h),
    // Grabbed by its border and its name tab; inside, the board is as if it were not there.
    contains: (w, h, x, y) => inBox(w, h, x, y) && (x < 10 || y < 26 || x > w - 10 || y > h - 10),
    decorate(ctx, w) {
      const tw = Math.min(140, w * 0.5)
      line(ctx, [0, 24], [tw - 10, 24], [tw, 14], [tw, 0])
    },
    textBox: (w) => ({ x: 6, y: 2, w: Math.max(1, Math.min(140, w * 0.5) - 14), h: 20 }),
  },
  {
    name: `${lib}.boundary`,
    library: lib,
    defaultSize: { w: 70, h: 50 },
    outline(p, w, h) {
      const r = Math.min(h / 2, w * 0.4)
      p.moveTo(w - r * 2, h / 2)
      p.arc(w - r, h / 2, r, Math.PI, Math.PI * 3)
    },
    contains: inBox,
    decorate(ctx, w, h) {
      const r = Math.min(h / 2, w * 0.4)
      line(ctx, [0, h / 2 - r], [0, h / 2 + r])
      line(ctx, [0, h / 2], [w - r * 2, h / 2])
    },
    textBox: under,
  },
  {
    name: `${lib}.control`,
    library: lib,
    defaultSize: { w: 50, h: 50 },
    ...ellipse,
    decorate: (ctx, w) => line(ctx, [w * 0.6, -5], [w * 0.45, 0], [w * 0.6, 5]),
    textBox: under,
  },
  {
    name: `${lib}.entity`,
    library: lib,
    defaultSize: { w: 50, h: 50 },
    ...ellipse,
    decorate: (ctx, w, h) => line(ctx, [w * 0.1, h + 2], [w * 0.9, h + 2]),
    textBox: (w, h) => ({ x: -50, y: h + 8, w: w + 100, h: 40 }),
  },
]

export function registerUmlShapes(): void {
  UML_SHAPES.forEach(registerShape)
}
