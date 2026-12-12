import { registerShape, type ShapeDefinition } from '../registry'
import { ellipse, inBox, line, pad, rectangle, rounded } from './common'

const lib = 'dfd'

/** The id band at the top of a Gane-Sarson process (sections go under the main text, so the band is only a line). */
const BAND = 26

/** The data flow library (W4): Yourdon's process, entity and store, and Gane-Sarson's. */
export const DFD_SHAPES: ShapeDefinition[] = [
  { name: `${lib}.process`, library: lib, defaultSize: { w: 120, h: 120 }, ...ellipse, textBox: (w, h) => pad(w, h, 0.17, 0.17) },
  { name: `${lib}.entity`, library: lib, defaultSize: { w: 140, h: 80 }, ...rectangle, textBox: (w, h) => pad(w, h, 0.06, 0.1) },
  {
    // Two lines, above and below the store's name.
    name: `${lib}.store`,
    library: lib,
    defaultSize: { w: 160, h: 60 },
    outline(p, w, h) {
      p.moveTo(0, 0)
      p.lineTo(w, 0)
      p.moveTo(0, h)
      p.lineTo(w, h)
    },
    contains: inBox,
    open: true,
    textBox: (w, h) => pad(w, h, 0.04, 0.1),
    anchors: (w, h) => ({ top: { x: w / 2, y: 0 }, right: { x: w, y: h / 2 }, bottom: { x: w / 2, y: h }, left: { x: 0, y: h / 2 } }),
  },
  {
    name: `${lib}.gs-process`,
    library: lib,
    defaultSize: { w: 140, h: 110 },
    ...rounded(12),
    decorate: (ctx, w, h) => line(ctx, [0, Math.min(BAND, h / 3)], [w, Math.min(BAND, h / 3)]),
    textBox: (w, h) => ({ x: w * 0.06, y: Math.min(BAND, h / 3) + 4, w: w * 0.88, h: Math.max(1, h - Math.min(BAND, h / 3) - 8) }),
  },
  {
    // A square with a shadow along its right and bottom edges.
    name: `${lib}.gs-entity`,
    library: lib,
    defaultSize: { w: 110, h: 90 },
    ...rectangle,
    decorate(ctx, w, h) {
      ctx.lineWidth = 5
      line(ctx, [6, h + 2.5], [w + 2.5, h + 2.5], [w + 2.5, 6])
    },
    textBox: (w, h) => pad(w, h, 0.08, 0.1),
  },
  {
    // Open on the right, with the id cell on the left (a line: sections go under the main text).
    name: `${lib}.gs-store`,
    library: lib,
    defaultSize: { w: 170, h: 50 },
    outline(p, w, h) {
      p.moveTo(w, 0)
      p.lineTo(0, 0)
      p.lineTo(0, h)
      p.lineTo(w, h)
    },
    contains: inBox,
    open: true,
    decorate: (ctx, _w, h) => line(ctx, [40, 0], [40, h]),
    textBox: (w, h) => ({ x: 46, y: 4, w: Math.max(1, w - 50), h: Math.max(1, h - 8) }),
  },
]

export function registerDfdShapes(): void {
  DFD_SHAPES.forEach(registerShape)
}
