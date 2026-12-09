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

/** The UML library (spec Q7): class, component, use case and state diagram shapes. */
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
]

export function registerUmlShapes(): void {
  UML_SHAPES.forEach(registerShape)
}
