import { registerShape, type ShapeDefinition } from '../registry'
import { anchorsAt, diamond, ellipse, fractions, inBox, inRounded, line, pad, polygon, rectangle } from './common'

const lib = 'flowchart'

/** The wavy bottom of a document, from its right edge to its left, at `bottom` of the height. */
function wave(p: CanvasPath, x: number, w: number, h: number, top: number) {
  p.moveTo(x, top)
  p.lineTo(x + w, top)
  p.lineTo(x + w, top + h * 0.85)
  p.bezierCurveTo(x + w * 0.75, top + h * 0.65, x + w * 0.25, top + h * 1.05, x, top + h * 0.85)
  p.closePath()
}

/** The wave's bottom edge under `x` (in its own frame), from the same curve, its x taken as linear. */
function waveBottom(w: number, h: number, x: number): number {
  const t = 1 - x / w
  const u = 1 - t
  return h * (u ** 3 * 0.85 + 3 * u * u * t * 0.65 + 3 * u * t * t * 1.05 + t ** 3 * 0.85)
}

/** The flowchart library: the ISO 5807 symbols people use. */
export const FLOWCHART_SHAPES: ShapeDefinition[] = [
  { name: `${lib}.process`, library: lib, defaultSize: { w: 160, h: 80 }, ...rectangle, textBox: (w, h) => pad(w, h, 0.06, 0.1) },
  {
    name: `${lib}.decision`,
    library: lib,
    defaultSize: { w: 160, h: 110 },
    ...fractions([[0.5, 0], [1, 0.5], [0.5, 1], [0, 0.5]]),
    textBox: (w, h) => pad(w, h, 0.22, 0.22),
  },
  {
    name: `${lib}.terminator`,
    library: lib,
    defaultSize: { w: 160, h: 60 },
    outline: (p, w, h) => p.roundRect(0, 0, w, h, Math.min(w, h) / 2),
    contains: (w, h, x, y) => inRounded(w, h, Math.min(w, h) / 2, x, y),
    textBox: (w, h) => pad(w, h, 0.12, 0.1),
  },
  {
    name: `${lib}.data`,
    library: lib,
    defaultSize: { w: 160, h: 80 },
    ...fractions([[0.15, 0], [1, 0], [0.85, 1], [0, 1]]),
    textBox: (w, h) => pad(w, h, 0.18, 0.1),
    anchors: anchorsAt((w, h) => ({ top: [w / 2, 0], right: [w * 0.925, h / 2], bottom: [w / 2, h], left: [w * 0.075, h / 2] })),
  },
  {
    name: `${lib}.document`,
    library: lib,
    defaultSize: { w: 160, h: 90 },
    outline: (p, w, h) => wave(p, 0, w, h, 0),
    contains: (w, h, x, y) => inBox(w, h, x, y) && y <= waveBottom(w, h, x),
    textBox: (w, h) => ({ x: w * 0.06, y: h * 0.06, w: w * 0.88, h: h * 0.7 }),
    anchors: anchorsAt((w, h) => ({ top: [w / 2, 0], right: [w, h * 0.45], bottom: [w / 2, h * 0.85], left: [0, h * 0.45] })),
  },
  {
    name: `${lib}.multi-document`,
    library: lib,
    defaultSize: { w: 160, h: 100 },
    // The front page; the two behind it are drawn as their visible edges.
    outline: (p, w, h) => wave(p, 0, w * 0.9, h * 0.9, h * 0.1),
    // The front page, or one of the two behind it.
    contains: (w, h, x, y) =>
      (inBox(w * 0.9, h, x, y) && y >= h * 0.1 && y <= h * 0.1 + waveBottom(w * 0.9, h * 0.9, x)) ||
      inBox(w * 0.9, h * 0.77, x - w * 0.1, y) ||
      inBox(w * 0.9, h * 0.77, x - w * 0.05, y - h * 0.05),
    decorate(ctx, w, h) {
      line(ctx, [w * 0.05, h * 0.1], [w * 0.05, h * 0.05], [w * 0.95, h * 0.05], [w * 0.95, h * 0.82])
      line(ctx, [w * 0.1, h * 0.05], [w * 0.1, 0], [w, 0], [w, h * 0.77])
    },
    textBox: (w, h) => ({ x: w * 0.06, y: h * 0.14, w: w * 0.78, h: h * 0.62 }),
    anchors: anchorsAt((w, h) => ({ top: [w / 2, 0], right: [w, h * 0.4], bottom: [w * 0.45, h * 0.87], left: [0, h * 0.5] })),
  },
  {
    name: `${lib}.predefined`,
    library: lib,
    defaultSize: { w: 160, h: 80 },
    ...rectangle,
    decorate(ctx, w, h) {
      line(ctx, [w * 0.1, 0], [w * 0.1, h])
      line(ctx, [w * 0.9, 0], [w * 0.9, h])
    },
    textBox: (w, h) => pad(w, h, 0.13, 0.1),
  },
  {
    name: `${lib}.manual-input`,
    library: lib,
    defaultSize: { w: 160, h: 80 },
    ...fractions([[0, 0.25], [1, 0], [1, 1], [0, 1]]),
    textBox: (w, h) => ({ x: w * 0.06, y: h * 0.3, w: w * 0.88, h: h * 0.62 }),
    anchors: anchorsAt((w, h) => ({ top: [w / 2, h * 0.125], right: [w, h / 2], bottom: [w / 2, h], left: [0, h * 0.625] })),
  },
  {
    name: `${lib}.manual-operation`,
    library: lib,
    defaultSize: { w: 160, h: 80 },
    ...fractions([[0, 0], [1, 0], [0.85, 1], [0.15, 1]]),
    textBox: (w, h) => pad(w, h, 0.18, 0.1),
    anchors: anchorsAt((w, h) => ({ top: [w / 2, 0], right: [w * 0.925, h / 2], bottom: [w / 2, h], left: [w * 0.075, h / 2] })),
  },
  {
    name: `${lib}.preparation`,
    library: lib,
    defaultSize: { w: 160, h: 80 },
    ...fractions([[0.15, 0], [0.85, 0], [1, 0.5], [0.85, 1], [0.15, 1], [0, 0.5]]),
    textBox: (w, h) => pad(w, h, 0.17, 0.1),
  },
  {
    name: `${lib}.database`,
    library: lib,
    defaultSize: { w: 120, h: 100 },
    outline(p, w, h) {
      const ry = Math.min(h * 0.12, w / 4)
      p.moveTo(0, ry)
      p.lineTo(0, h - ry)
      p.ellipse(w / 2, h - ry, w / 2, ry, 0, Math.PI, 0, true)
      p.lineTo(w, ry)
      p.ellipse(w / 2, ry, w / 2, ry, 0, 0, Math.PI, true)
      p.closePath()
    },
    contains: inBox,
    decorate(ctx, w, h) {
      const ry = Math.min(h * 0.12, w / 4)
      ctx.beginPath()
      ctx.moveTo(w, ry)
      ctx.ellipse(w / 2, ry, w / 2, ry, 0, 0, Math.PI)
      ctx.stroke()
    },
    textBox: (w, h) => ({ x: w * 0.08, y: Math.min(h * 0.12, w / 4) * 2.2, w: w * 0.84, h: h - Math.min(h * 0.12, w / 4) * 3.2 }),
  },
  {
    name: `${lib}.delay`,
    library: lib,
    defaultSize: { w: 140, h: 80 },
    outline(p, w, h) {
      const r = Math.min(h / 2, w)
      p.moveTo(0, 0)
      p.lineTo(w - r, 0)
      p.arc(w - r, h / 2, r, -Math.PI / 2, Math.PI / 2)
      p.lineTo(0, h)
      p.closePath()
    },
    contains(w, h, x, y) {
      const r = Math.min(h / 2, w)
      return inBox(w, h, x, y) && (x <= w - r || (x - (w - r)) ** 2 + (y - h / 2) ** 2 <= r * r)
    },
    textBox: (w, h) => ({ x: w * 0.06, y: h * 0.1, w: w * 0.8, h: h * 0.8 }),
  },
  {
    name: `${lib}.display`,
    library: lib,
    defaultSize: { w: 160, h: 80 },
    outline(p, w, h) {
      p.moveTo(0, h / 2)
      p.lineTo(w * 0.15, 0)
      p.lineTo(w * 0.85, 0)
      p.quadraticCurveTo(w, 0, w, h / 2)
      p.quadraticCurveTo(w, h, w * 0.85, h)
      p.lineTo(w * 0.15, h)
      p.closePath()
    },
    contains: polygon((w, h) => [[0, h / 2], [w * 0.15, 0], [w * 0.9, 0], [w, h / 2], [w * 0.9, h], [w * 0.15, h]]).contains,
    textBox: (w, h) => pad(w, h, 0.17, 0.1),
  },
  {
    name: `${lib}.merge`,
    library: lib,
    defaultSize: { w: 100, h: 80 },
    ...fractions([[0, 0], [1, 0], [0.5, 1]]),
    textBox: (w, h) => ({ x: w * 0.22, y: h * 0.06, w: w * 0.56, h: h * 0.45 }),
    anchors: anchorsAt((w, h) => ({ top: [w / 2, 0], right: [w * 0.75, h / 2], bottom: [w / 2, h], left: [w * 0.25, h / 2] })),
  },
  { name: `${lib}.connector`, library: lib, defaultSize: { w: 50, h: 50 }, ...ellipse, textBox: (w, h) => pad(w, h, 0.15, 0.15) },
  {
    name: `${lib}.off-page`,
    library: lib,
    defaultSize: { w: 80, h: 80 },
    ...fractions([[0, 0], [1, 0], [1, 0.6], [0.5, 1], [0, 0.6]]),
    textBox: (w, h) => ({ x: w * 0.08, y: h * 0.08, w: w * 0.84, h: h * 0.5 }),
  },
  {
    name: `${lib}.annotation`,
    library: lib,
    defaultSize: { w: 140, h: 80 },
    open: true,
    outline(p, w, h) {
      p.moveTo(Math.min(20, w / 4), 0)
      p.lineTo(0, 0)
      p.lineTo(0, h)
      p.lineTo(Math.min(20, w / 4), h)
    },
    contains: inBox,
    textBox: (w, h) => ({ x: 10, y: 4, w: Math.max(1, w - 14), h: Math.max(1, h - 8) }),
  },
  {
    name: `${lib}.stored-data`,
    library: lib,
    defaultSize: { w: 160, h: 80 },
    outline(p, w, h) {
      const r = Math.min(w * 0.12, h / 2)
      p.moveTo(r, 0)
      p.lineTo(w, 0)
      p.quadraticCurveTo(w - r * 2, h / 2, w, h)
      p.lineTo(r, h)
      p.quadraticCurveTo(-r, h / 2, r, 0)
      p.closePath()
    },
    contains: inBox,
    textBox: (w, h) => pad(w, h, 0.14, 0.1),
  },
  {
    name: `${lib}.internal-storage`,
    library: lib,
    defaultSize: { w: 120, h: 90 },
    ...rectangle,
    decorate: (ctx, w, h) => {
      line(ctx, [Math.min(16, w / 5), 0], [Math.min(16, w / 5), h])
      line(ctx, [0, Math.min(16, h / 5)], [w, Math.min(16, h / 5)])
    },
    textBox: (w, h) => ({ x: Math.min(16, w / 5) + 4, y: Math.min(16, h / 5) + 4, w: Math.max(1, w - Math.min(16, w / 5) - 8), h: Math.max(1, h - Math.min(16, h / 5) - 8) }),
  },
  {
    name: `${lib}.loop-limit`,
    library: lib,
    defaultSize: { w: 160, h: 80 },
    ...fractions([[0.15, 0], [0.85, 0], [1, 0.3], [1, 1], [0, 1], [0, 0.3]]),
    textBox: (w, h) => pad(w, h, 0.08, 0.2),
  },
  {
    name: `${lib}.sort`,
    library: lib,
    defaultSize: { w: 100, h: 100 },
    ...diamond,
    decorate: (ctx, w, h) => line(ctx, [0, h / 2], [w, h / 2]),
    textBox: (w, h) => pad(w, h, 0.25, 0.25),
  },
  {
    name: `${lib}.collate`,
    library: lib,
    defaultSize: { w: 80, h: 100 },
    outline(p, w, h) {
      p.moveTo(0, 0)
      p.lineTo(w, 0)
      p.lineTo(0, h)
      p.lineTo(w, h)
      p.closePath()
    },
    contains: (w, h, x, y) => inBox(w, h, x, y) && Math.abs(x - w / 2) <= Math.abs(y - h / 2) * (w / h),
    textBox: (w, h) => ({ x: -40, y: h + 4, w: w + 80, h: 40 }),
  },
  {
    name: `${lib}.extract`,
    library: lib,
    defaultSize: { w: 100, h: 80 },
    ...fractions([[0.5, 0], [1, 1], [0, 1]]),
    textBox: (w, h) => ({ x: w * 0.22, y: h * 0.45, w: w * 0.56, h: h * 0.5 }),
    anchors: anchorsAt((w, h) => ({ top: [w / 2, 0], right: [w * 0.75, h / 2], bottom: [w / 2, h], left: [w * 0.25, h / 2] })),
  },
  {
    name: `${lib}.summing-junction`,
    library: lib,
    defaultSize: { w: 60, h: 60 },
    ...ellipse,
    decorate(ctx, w, h) {
      const k = Math.SQRT1_2 / 2
      line(ctx, [w * (0.5 - k), h * (0.5 - k)], [w * (0.5 + k), h * (0.5 + k)])
      line(ctx, [w * (0.5 + k), h * (0.5 - k)], [w * (0.5 - k), h * (0.5 + k)])
    },
    textBox: (w, h) => ({ x: -50, y: h + 4, w: w + 100, h: 40 }),
  },
  {
    name: `${lib}.or`,
    library: lib,
    defaultSize: { w: 60, h: 60 },
    ...ellipse,
    decorate(ctx, w, h) {
      line(ctx, [w / 2, 0], [w / 2, h])
      line(ctx, [0, h / 2], [w, h / 2])
    },
    textBox: (w, h) => ({ x: -50, y: h + 4, w: w + 100, h: 40 }),
  },
  {
    name: `${lib}.card`,
    library: lib,
    defaultSize: { w: 140, h: 90 },
    ...fractions([[0.18, 0], [1, 0], [1, 1], [0, 1], [0, 0.25]]),
    textBox: (w, h) => pad(w, h, 0.1, 0.2),
  },
  {
    name: `${lib}.paper-tape`,
    library: lib,
    defaultSize: { w: 160, h: 90 },
    outline(p, w, h) {
      p.moveTo(0, h * 0.1)
      p.bezierCurveTo(w * 0.25, -h * 0.1, w * 0.25, h * 0.3, w * 0.5, h * 0.1)
      p.bezierCurveTo(w * 0.75, -h * 0.1, w * 0.75, h * 0.3, w, h * 0.1)
      p.lineTo(w, h * 0.9)
      p.bezierCurveTo(w * 0.75, h * 1.1, w * 0.75, h * 0.7, w * 0.5, h * 0.9)
      p.bezierCurveTo(w * 0.25, h * 1.1, w * 0.25, h * 0.7, 0, h * 0.9)
      p.closePath()
    },
    contains: inBox,
    textBox: (w, h) => pad(w, h, 0.06, 0.22),
  },
  {
    name: `${lib}.direct-access-storage`,
    library: lib,
    defaultSize: { w: 160, h: 80 },
    outline(p, w, h) {
      const rx = Math.min(w * 0.12, h / 2)
      p.moveTo(rx, 0)
      p.lineTo(w - rx, 0)
      p.ellipse(w - rx, h / 2, rx, h / 2, 0, -Math.PI / 2, Math.PI / 2)
      p.lineTo(rx, h)
      p.ellipse(rx, h / 2, rx, h / 2, 0, Math.PI / 2, Math.PI * 1.5)
      p.closePath()
    },
    contains: inBox,
    decorate(ctx, w, h) {
      const rx = Math.min(w * 0.12, h / 2)
      ctx.beginPath()
      ctx.ellipse(w - rx, h / 2, rx, h / 2, 0, Math.PI / 2, Math.PI * 1.5)
      ctx.stroke()
    },
    textBox: (w, h) => ({ x: Math.min(w * 0.12, h / 2), y: h * 0.1, w: Math.max(1, w - Math.min(w * 0.12, h / 2) * 3), h: h * 0.8 }),
  },
  {
    name: `${lib}.sequential-access`,
    library: lib,
    defaultSize: { w: 80, h: 80 },
    outline(p, w, h) {
      const r = Math.min(w, h) / 2
      p.moveTo(w / 2, h / 2 + r)
      p.arc(w / 2, h / 2, r, Math.PI / 2, Math.PI * 2.5)
      p.lineTo(w, h / 2 + r)
      p.closePath()
    },
    contains: inBox,
    textBox: (w, h) => pad(w, h, 0.18, 0.18),
  },
]

export function registerFlowchartShapes(): void {
  FLOWCHART_SHAPES.forEach(registerShape)
}
