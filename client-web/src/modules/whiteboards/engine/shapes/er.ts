import { registerShape, type ShapeDefinition } from '../registry'
import { compartments, diamond, ellipse, line, pad, rectangle } from './common'

const lib = 'er'
const entity = compartments(['attributes'])

/** The ER library (spec Q7): entities with their attributes for crow's foot, and Chen's shapes. */
export const ER_SHAPES: ShapeDefinition[] = [
  {
    name: `${lib}.entity`,
    library: lib,
    defaultSize: { w: 200, h: 140 },
    ...rectangle,
    textBox: entity.textBox,
    sections: entity.sections,
    decorate: (ctx, w, h, _family, lines) => entity.dividers(ctx, w, h, lines),
  },
  {
    name: `${lib}.weak-entity`,
    library: lib,
    defaultSize: { w: 160, h: 80 },
    ...rectangle,
    decorate: (ctx, w, h) => ctx.strokeRect(5, 5, w - 10, h - 10),
    textBox: (w, h) => pad(w, h, 0.08, 0.12),
  },
  { name: `${lib}.relationship`, library: lib, defaultSize: { w: 140, h: 90 }, ...diamond, textBox: (w, h) => pad(w, h, 0.22, 0.22) },
  { name: `${lib}.attribute`, library: lib, defaultSize: { w: 140, h: 60 }, ...ellipse, textBox: (w, h) => pad(w, h, 0.14, 0.14) },
  {
    name: `${lib}.key-attribute`,
    library: lib,
    defaultSize: { w: 140, h: 60 },
    ...ellipse,
    // The key underlined.
    decorate: (ctx, w, h) => line(ctx, [w * 0.3, h * 0.72], [w * 0.7, h * 0.72]),
    textBox: (w, h) => pad(w, h, 0.14, 0.14),
  },
]

export function registerErShapes(): void {
  ER_SHAPES.forEach(registerShape)
}
