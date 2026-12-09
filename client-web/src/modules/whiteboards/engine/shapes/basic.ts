import { registerShape, type ShapeDefinition } from '../registry'

const pad = (w: number, h: number, fx: number, fy: number) => ({ x: w * fx, y: h * fy, w: w * (1 - 2 * fx), h: h * (1 - 2 * fy) })

export const BASIC_SHAPES: ShapeDefinition[] = [
  {
    name: 'basic.rectangle',
    library: 'basic',
    outline: (p, w, h) => p.rect(0, 0, w, h),
    contains: (w, h, x, y) => x >= 0 && y >= 0 && x <= w && y <= h,
    textBox: (w, h) => pad(w, h, 0.06, 0.08),
  },
  {
    name: 'basic.rounded',
    library: 'basic',
    outline: (p, w, h) => p.roundRect(0, 0, w, h, Math.min(w, h) * 0.2),
    contains: (w, h, x, y) => x >= 0 && y >= 0 && x <= w && y <= h,
    textBox: (w, h) => pad(w, h, 0.08, 0.1),
  },
  {
    name: 'basic.ellipse',
    library: 'basic',
    outline: (p, w, h) => p.ellipse(w / 2, h / 2, w / 2, h / 2, 0, 0, Math.PI * 2),
    contains: (w, h, x, y) => ((x - w / 2) / (w / 2)) ** 2 + ((y - h / 2) / (h / 2)) ** 2 <= 1,
    textBox: (w, h) => pad(w, h, 0.15, 0.15),
  },
  {
    name: 'basic.diamond',
    library: 'basic',
    outline: (p, w, h) => {
      p.moveTo(w / 2, 0)
      p.lineTo(w, h / 2)
      p.lineTo(w / 2, h)
      p.lineTo(0, h / 2)
      p.closePath()
    },
    contains: (w, h, x, y) => Math.abs(x - w / 2) / (w / 2) + Math.abs(y - h / 2) / (h / 2) <= 1,
    textBox: (w, h) => pad(w, h, 0.25, 0.25),
  },
  {
    name: 'basic.triangle',
    library: 'basic',
    outline: (p, w, h) => {
      p.moveTo(w / 2, 0)
      p.lineTo(w, h)
      p.lineTo(0, h)
      p.closePath()
    },
    // Apex at the top center: at height y the triangle spans half its width times y / h on each side.
    contains: (w, h, x, y) => y >= 0 && y <= h && Math.abs(x - w / 2) <= (w / 2) * (y / h),
    textBox: (w, h) => ({ x: w * 0.25, y: h * 0.45, w: w * 0.5, h: h * 0.5 }),
    // The sides' middles are off the outline: the apex, and the middles of the slanted sides.
    anchors: (w, h) => ({ top: { x: w / 2, y: 0 }, right: { x: w * 0.75, y: h / 2 }, bottom: { x: w / 2, y: h }, left: { x: w * 0.25, y: h / 2 } }),
  },
]

export function registerBasicShapes(): void {
  BASIC_SHAPES.forEach(registerShape)
}
