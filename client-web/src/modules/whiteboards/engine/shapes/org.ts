import { registerShape, type ShapeDefinition } from '../registry'
import { line, rounded } from './common'

const lib = 'org'

/** A card: the name on top, the role under it (a section). */
const card = {
  ...rounded(10),
  textBox: (w: number, h: number) => ({ x: w * 0.06, y: h * 0.12, w: w * 0.88, h: h * 0.42 }),
  sections: [{ key: 'role', box: (w: number, h: number) => ({ x: w * 0.06, y: h * 0.58, w: w * 0.88, h: h * 0.36 }) }],
}

/** The org chart library (spec Q7). */
export const ORG_SHAPES: ShapeDefinition[] = [
  {
    name: `${lib}.person`,
    library: lib,
    defaultSize: { w: 220, h: 90 },
    ...card,
    // A band along the top, in the outline's color.
    decorate: (ctx, w) => {
      ctx.lineWidth = 6
      line(ctx, [10, 3], [w - 10, 3])
    },
  },
  {
    name: `${lib}.team`,
    library: lib,
    defaultSize: { w: 200, h: 80 },
    ...rounded(10),
    decorate: (ctx, w, h) => {
      ctx.beginPath()
      ctx.roundRect(5, 5, w - 10, h - 10, 6)
      ctx.stroke()
    },
    textBox: (w, h) => ({ x: w * 0.08, y: h * 0.12, w: w * 0.84, h: h * 0.76 }),
  },
  { name: `${lib}.vacancy`, library: lib, defaultSize: { w: 220, h: 90 }, ...card, dashed: true },
]

export function registerOrgShapes(): void {
  ORG_SHAPES.forEach(registerShape)
}
