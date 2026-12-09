import { registerShape, type ShapeDefinition } from '../registry'
import { circle, diamond, ellipse, fractions, inBox, inRounded, line, pad, rounded, under } from './common'

const lib = 'bpmn'

const event = { defaultSize: { w: 50, h: 50 }, ...ellipse, textBox: under }
const gateway = { defaultSize: { w: 60, h: 60 }, ...diamond, textBox: under }

/** The BPMN library (spec Q7): activities, events, gateways and data; pools and lanes are the swimlane type. */
export const BPMN_SHAPES: ShapeDefinition[] = [
  { name: `${lib}.task`, library: lib, defaultSize: { w: 160, h: 90 }, ...rounded(10), textBox: (w, h) => pad(w, h, 0.08, 0.1) },
  {
    name: `${lib}.subprocess`,
    library: lib,
    defaultSize: { w: 180, h: 110 },
    ...rounded(10),
    // The collapsed marker: a small square with a plus at the bottom center.
    decorate(ctx, w, h) {
      const s = 14
      ctx.strokeRect(w / 2 - s / 2, h - s - 4, s, s)
      line(ctx, [w / 2 - 4, h - 4 - s / 2], [w / 2 + 4, h - 4 - s / 2])
      line(ctx, [w / 2, h - s], [w / 2, h - 8])
    },
    textBox: (w, h) => ({ x: w * 0.08, y: h * 0.08, w: w * 0.84, h: h * 0.66 }),
  },
  { name: `${lib}.start-event`, library: lib, style: { stroke: 'green' }, ...event },
  {
    name: `${lib}.intermediate-event`,
    library: lib,
    style: { stroke: 'orange' },
    ...event,
    decorate: (ctx, w, h) => circle(ctx, w / 2, h / 2, Math.min(w, h) / 2 - 4),
  },
  {
    name: `${lib}.end-event`,
    library: lib,
    style: { stroke: 'red' },
    ...event,
    decorate(ctx, w, h) {
      ctx.lineWidth = 4
      circle(ctx, w / 2, h / 2, Math.min(w, h) / 2 - 2)
    },
  },
  {
    name: `${lib}.gateway-exclusive`,
    library: lib,
    ...gateway,
    decorate(ctx, w, h) {
      ctx.lineWidth = 3
      line(ctx, [w * 0.35, h * 0.35], [w * 0.65, h * 0.65])
      line(ctx, [w * 0.65, h * 0.35], [w * 0.35, h * 0.65])
    },
  },
  {
    name: `${lib}.gateway-parallel`,
    library: lib,
    ...gateway,
    decorate(ctx, w, h) {
      ctx.lineWidth = 3
      line(ctx, [w / 2, h * 0.3], [w / 2, h * 0.7])
      line(ctx, [w * 0.3, h / 2], [w * 0.7, h / 2])
    },
  },
  {
    name: `${lib}.gateway-inclusive`,
    library: lib,
    ...gateway,
    decorate(ctx, w, h) {
      ctx.lineWidth = 3
      circle(ctx, w / 2, h / 2, Math.min(w, h) * 0.2)
    },
  },
  {
    name: `${lib}.gateway-event`,
    library: lib,
    ...gateway,
    decorate(ctx, w, h) {
      const r = Math.min(w, h)
      circle(ctx, w / 2, h / 2, r * 0.24)
      circle(ctx, w / 2, h / 2, r * 0.19)
      const k = r * 0.11
      const pts: [number, number][] = [0, 1, 2, 3, 4].map((i) => {
        const a = -Math.PI / 2 + (i * Math.PI * 2) / 5
        return [w / 2 + Math.cos(a) * k, h / 2 + Math.sin(a) * k]
      })
      line(ctx, ...pts, pts[0])
    },
  },
  {
    name: `${lib}.data-object`,
    library: lib,
    defaultSize: { w: 50, h: 65 },
    ...fractions([[0, 0], [0.7, 0], [1, 0.25], [1, 1], [0, 1]]),
    decorate: (ctx, w, h) => line(ctx, [w * 0.7, 0], [w * 0.7, h * 0.25], [w, h * 0.25]),
    textBox: under,
  },
  {
    name: `${lib}.data-store`,
    library: lib,
    defaultSize: { w: 70, h: 60 },
    outline(p, w, h) {
      const ry = h * 0.15
      p.moveTo(0, ry)
      p.lineTo(0, h - ry)
      p.ellipse(w / 2, h - ry, w / 2, ry, 0, Math.PI, 0, true)
      p.lineTo(w, ry)
      p.ellipse(w / 2, ry, w / 2, ry, 0, 0, Math.PI, true)
      p.closePath()
    },
    contains: inBox,
    decorate(ctx, w, h) {
      const ry = h * 0.15
      ctx.beginPath()
      ctx.moveTo(w, ry)
      ctx.ellipse(w / 2, ry, w / 2, ry, 0, 0, Math.PI)
      ctx.stroke()
    },
    textBox: under,
  },
  {
    name: `${lib}.annotation`,
    library: lib,
    defaultSize: { w: 140, h: 70 },
    open: true,
    outline(p, w, h) {
      p.moveTo(Math.min(16, w / 4), 0)
      p.lineTo(0, 0)
      p.lineTo(0, h)
      p.lineTo(Math.min(16, w / 4), h)
    },
    contains: inBox,
    textBox: (w, h) => ({ x: 10, y: 4, w: Math.max(1, w - 14), h: Math.max(1, h - 8) }),
  },
  {
    name: `${lib}.group`,
    library: lib,
    defaultSize: { w: 300, h: 200 },
    open: true,
    dashed: true,
    outline: (p, w, h) => p.roundRect(0, 0, w, h, 12),
    // Grabbed by its border; inside, the board is as if it were not there.
    contains: (w, h, x, y) => inRounded(w, h, 12, x, y) && !(x > 10 && y > 10 && x < w - 10 && y < h - 10),
    textBox: (w) => ({ x: 10, y: 6, w: Math.max(1, w - 20), h: 26 }),
  },
]

export function registerBpmnShapes(): void {
  BPMN_SHAPES.forEach(registerShape)
}
