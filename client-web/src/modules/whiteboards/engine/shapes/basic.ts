import { registerShape, type ShapeDefinition } from '../registry'
import { anchorsAt, fractions, inBox, inEllipse, inPolygon, inRounded, pad, polygon } from './common'
import { FLOWCHART_SHAPES } from './flowchart'

/** A five-pointed star's corners for a size: the tips on the box's ellipse, the inner corners at 0.38 of it. */
function star(w: number, h: number): [number, number][] {
  return Array.from({ length: 10 }, (_, i) => {
    const r = i % 2 ? 0.38 : 1
    const a = -Math.PI / 2 + (i * Math.PI) / 5
    return [w / 2 + (w / 2) * r * Math.cos(a), h / 2 + (h / 2) * r * Math.sin(a)] as [number, number]
  })
}

/** A brace along the box's height, its point toward the middle of `side`. */
function brace(side: 'left' | 'right'): Pick<ShapeDefinition, 'outline'> {
  return {
    outline(p, w, h) {
      const [edge, mid] = side === 'left' ? [w, 0] : [0, w]
      const c = w / 2
      p.moveTo(edge, 0)
      p.quadraticCurveTo(c, 0, c, h * 0.1)
      p.lineTo(c, h * 0.4)
      p.quadraticCurveTo(c, h / 2, mid, h / 2)
      p.quadraticCurveTo(c, h / 2, c, h * 0.6)
      p.lineTo(c, h * 0.9)
      p.quadraticCurveTo(c, h, edge, h)
    },
  }
}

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
  // W1: the rest of the everyday shapes.
  {
    name: 'basic.star',
    library: 'basic',
    defaultSize: { w: 120, h: 120 },
    ...polygon(star),
    textBox: (w, h) => pad(w, h, 0.3, 0.35),
    anchors: anchorsAt((w, h) => {
      const c = star(w, h)
      return { top: c[0], right: c[2], bottom: c[5], left: c[8] }
    }),
  },
  {
    name: 'basic.arrow-right',
    library: 'basic',
    ...fractions([[0, 0.3], [0.6, 0.3], [0.6, 0], [1, 0.5], [0.6, 1], [0.6, 0.7], [0, 0.7]]),
    textBox: (w, h) => ({ x: w * 0.04, y: h * 0.32, w: w * 0.7, h: h * 0.36 }),
    anchors: anchorsAt((w, h) => ({ top: [w * 0.3, h * 0.3], right: [w, h / 2], bottom: [w * 0.3, h * 0.7], left: [0, h / 2] })),
  },
  {
    name: 'basic.arrow-left',
    library: 'basic',
    ...fractions([[1, 0.3], [0.4, 0.3], [0.4, 0], [0, 0.5], [0.4, 1], [0.4, 0.7], [1, 0.7]]),
    textBox: (w, h) => ({ x: w * 0.26, y: h * 0.32, w: w * 0.7, h: h * 0.36 }),
    anchors: anchorsAt((w, h) => ({ top: [w * 0.7, h * 0.3], right: [w, h / 2], bottom: [w * 0.7, h * 0.7], left: [0, h / 2] })),
  },
  {
    name: 'basic.arrow-both',
    library: 'basic',
    ...fractions([[0, 0.5], [0.25, 0], [0.25, 0.3], [0.75, 0.3], [0.75, 0], [1, 0.5], [0.75, 1], [0.75, 0.7], [0.25, 0.7], [0.25, 1]]),
    textBox: (w, h) => ({ x: w * 0.2, y: h * 0.32, w: w * 0.6, h: h * 0.36 }),
    anchors: anchorsAt((w, h) => ({ top: [w / 2, h * 0.3], right: [w, h / 2], bottom: [w / 2, h * 0.7], left: [0, h / 2] })),
  },
  {
    name: 'basic.pentagon',
    library: 'basic',
    defaultSize: { w: 140, h: 130 },
    ...fractions([[0.5, 0], [1, 0.38], [0.82, 1], [0.18, 1], [0, 0.38]]),
    textBox: (w, h) => pad(w, h, 0.2, 0.25),
    anchors: anchorsAt((w, h) => ({ top: [w / 2, 0], right: [w, h * 0.38], bottom: [w / 2, h], left: [0, h * 0.38] })),
  },
  {
    name: 'basic.hexagon',
    library: 'basic',
    ...fractions([[0.25, 0], [0.75, 0], [1, 0.5], [0.75, 1], [0.25, 1], [0, 0.5]]),
    textBox: (w, h) => pad(w, h, 0.18, 0.1),
  },
  {
    name: 'basic.octagon',
    library: 'basic',
    defaultSize: { w: 120, h: 120 },
    ...fractions([[0.3, 0], [0.7, 0], [1, 0.3], [1, 0.7], [0.7, 1], [0.3, 1], [0, 0.7], [0, 0.3]]),
    textBox: (w, h) => pad(w, h, 0.12, 0.12),
  },
  {
    name: 'basic.parallelogram',
    library: 'basic',
    ...fractions([[0.2, 0], [1, 0], [0.8, 1], [0, 1]]),
    textBox: (w, h) => pad(w, h, 0.2, 0.1),
    anchors: anchorsAt((w, h) => ({ top: [w * 0.6, 0], right: [w * 0.9, h / 2], bottom: [w * 0.4, h], left: [w * 0.1, h / 2] })),
  },
  {
    name: 'basic.trapezoid',
    library: 'basic',
    ...fractions([[0.2, 0], [0.8, 0], [1, 1], [0, 1]]),
    textBox: (w, h) => pad(w, h, 0.18, 0.1),
    anchors: anchorsAt((w, h) => ({ top: [w / 2, 0], right: [w * 0.9, h / 2], bottom: [w / 2, h], left: [w * 0.1, h / 2] })),
  },
  { ...FLOWCHART_SHAPES.find((s) => s.name === 'flowchart.database')!, name: 'basic.cylinder', library: 'basic' },
  {
    name: 'basic.cloud',
    library: 'basic',
    defaultSize: { w: 180, h: 120 },
    // Eight bumps between points at 0.85 of the box's ellipse; each bump's top touches the ellipse, at the sides' middles too.
    outline(p, w, h) {
      const at = (r: number, a: number): [number, number] => [w / 2 + (w / 2) * r * Math.cos(a), h / 2 + (h / 2) * r * Math.sin(a)]
      const step = Math.PI / 4
      p.moveTo(...at(0.85, -step / 2))
      for (let i = 0; i < 8; i++) {
        const a = -step / 2 + i * step
        p.quadraticCurveTo(...at(1.215, a + step / 2), ...at(0.85, a + step))
      }
      p.closePath()
    },
    // ponytail: hit test on the ellipse, so the dips between bumps grab too.
    contains: inEllipse,
    textBox: (w, h) => pad(w, h, 0.2, 0.22),
  },
  {
    name: 'basic.cross',
    library: 'basic',
    defaultSize: { w: 100, h: 100 },
    ...fractions([[0.33, 0], [0.67, 0], [0.67, 0.33], [1, 0.33], [1, 0.67], [0.67, 0.67], [0.67, 1], [0.33, 1], [0.33, 0.67], [0, 0.67], [0, 0.33], [0.33, 0.33]]),
    textBox: (w, h) => pad(w, h, 0.34, 0.34),
  },
  {
    name: 'basic.speech-bubble',
    library: 'basic',
    defaultSize: { w: 180, h: 120 },
    outline(p, w, h) {
      const b = h * 0.8
      const r = Math.min(w, b) * 0.15
      // Corners as curves: the SVG export draws no arcTo.
      p.moveTo(r, 0)
      p.lineTo(w - r, 0)
      p.quadraticCurveTo(w, 0, w, r)
      p.lineTo(w, b - r)
      p.quadraticCurveTo(w, b, w - r, b)
      p.lineTo(w * 0.35, b)
      p.lineTo(w * 0.15, h)
      p.lineTo(w * 0.2, b)
      p.lineTo(r, b)
      p.quadraticCurveTo(0, b, 0, b - r)
      p.lineTo(0, r)
      p.quadraticCurveTo(0, 0, r, 0)
      p.closePath()
    },
    contains: (w, h, x, y) =>
      inRounded(w, h * 0.8, Math.min(w, h * 0.8) * 0.15, x, y)
      || inPolygon([{ x: w * 0.2, y: h * 0.79 }, { x: w * 0.35, y: h * 0.79 }, { x: w * 0.15, y: h }], x, y),
    textBox: (w, h) => ({ x: w * 0.06, y: h * 0.06, w: w * 0.88, h: h * 0.68 }),
    anchors: anchorsAt((w, h) => ({ top: [w / 2, 0], right: [w, h * 0.4], bottom: [w / 2, h * 0.8], left: [0, h * 0.4] })),
  },
  {
    name: 'basic.brace-left',
    library: 'basic',
    defaultSize: { w: 40, h: 160 },
    open: true,
    ...brace('left'),
    contains: inBox,
    textBox: (_, h) => ({ x: -130, y: h / 2 - 20, w: 120, h: 40 }),
  },
  {
    name: 'basic.brace-right',
    library: 'basic',
    defaultSize: { w: 40, h: 160 },
    open: true,
    ...brace('right'),
    contains: inBox,
    textBox: (w, h) => ({ x: w + 10, y: h / 2 - 20, w: 120, h: 40 }),
  },
  {
    name: 'basic.chevron',
    library: 'basic',
    ...fractions([[0, 0], [0.75, 0], [1, 0.5], [0.75, 1], [0, 1], [0.25, 0.5]]),
    textBox: (w, h) => pad(w, h, 0.25, 0.15),
    anchors: anchorsAt((w, h) => ({ top: [w * 0.375, 0], right: [w, h / 2], bottom: [w * 0.375, h], left: [w * 0.25, h / 2] })),
  },
]

export function registerBasicShapes(): void {
  BASIC_SHAPES.forEach(registerShape)
}
