import { registerShape, type ShapeDefinition } from '../registry'
import { circle, compartments, fractions, inBox, inEllipse, line, pad, polygon, rectangle, under } from './common'

const lib = 'vsm'

const box = compartments(['data'], 34)

/** A burst of `spikes` points between two ellipses of the box. */
const burst = (spikes: number) =>
  polygon((w, h) =>
    Array.from({ length: spikes * 2 }, (_, i) => {
      const a = (Math.PI * i) / spikes - Math.PI / 2
      const r = i % 2 ? 0.62 : 1
      return [w / 2 + (w / 2) * r * Math.cos(a), h / 2 + (h / 2) * r * Math.sin(a)]
    }),
  )

/** The value stream mapping library (W4): the process box, inventory, flows of material and the timeline. */
export const VSM_SHAPES: ShapeDefinition[] = [
  {
    // The process name on top, its data (cycle time, uptime, …) in the box under it.
    name: `${lib}.process`,
    library: lib,
    defaultSize: { w: 160, h: 130 },
    ...rectangle,
    textBox: box.textBox,
    sections: box.sections,
    decorate: (ctx, w, h, _family, lines) => box.dividers(ctx, w, h, lines),
  },
  {
    name: `${lib}.inventory`,
    library: lib,
    defaultSize: { w: 70, h: 60 },
    style: { fill: 'yellow' },
    ...fractions([[0.5, 0], [1, 1], [0, 1]]),
    // The I inside, with its serifs.
    decorate(ctx, w, h) {
      ctx.lineWidth = 3
      line(ctx, [w / 2, h * 0.42], [w / 2, h * 0.82])
      line(ctx, [w * 0.42, h * 0.42], [w * 0.58, h * 0.42])
      line(ctx, [w * 0.42, h * 0.82], [w * 0.58, h * 0.82])
    },
    textBox: under,
  },
  {
    // A supplier or a customer: a building with a saw-tooth roof.
    name: `${lib}.factory`,
    library: lib,
    defaultSize: { w: 140, h: 100 },
    ...fractions([[0, 1], [0, 0.35], [1 / 3, 0.1], [1 / 3, 0.35], [2 / 3, 0.1], [2 / 3, 0.35], [1, 0.1], [1, 1]]),
    textBox: (w, h) => ({ x: w * 0.06, y: h * 0.4, w: w * 0.88, h: h * 0.56 }),
  },
  {
    name: `${lib}.truck`,
    library: lib,
    defaultSize: { w: 140, h: 80 },
    ...fractions([[0, 0.05], [0.66, 0.05], [0.66, 0.3], [0.86, 0.3], [1, 0.52], [1, 0.8], [0, 0.8]]),
    decorate(ctx, w, h) {
      const r = Math.min(w, h) * 0.09
      ctx.fillStyle = ctx.strokeStyle
      circle(ctx, w * 0.2, h * 0.86, r, true)
      circle(ctx, w * 0.8, h * 0.86, r, true)
    },
    textBox: (w, h) => ({ x: w * 0.04, y: h * 0.1, w: w * 0.58, h: h * 0.64 }),
  },
  {
    // Open on its left, three shelves.
    name: `${lib}.supermarket`,
    library: lib,
    defaultSize: { w: 80, h: 90 },
    outline(p, w, h) {
      p.moveTo(0, 0)
      p.lineTo(w, 0)
      p.lineTo(w, h)
      p.lineTo(0, h)
    },
    contains: inBox,
    open: true,
    decorate(ctx, w, h) {
      line(ctx, [0, h / 3], [w, h / 3])
      line(ctx, [0, (h * 2) / 3], [w, (h * 2) / 3])
    },
    textBox: under,
  },
  { name: `${lib}.kaizen`, library: lib, defaultSize: { w: 140, h: 100 }, style: { fill: 'yellow', stroke: 'red' }, ...burst(9), textBox: (w, h) => pad(w, h, 0.27, 0.27) },
  {
    // A head over a half-round body.
    name: `${lib}.operator`,
    library: lib,
    defaultSize: { w: 60, h: 70 },
    outline(p, w, h) {
      const r = Math.min(w, h) * 0.2
      p.moveTo(w / 2 + r, h * 0.28)
      p.arc(w / 2, h * 0.28, r, 0, Math.PI * 2)
      p.moveTo(w * 0.05, h)
      p.ellipse(w / 2, h, w * 0.45, h * 0.42, 0, Math.PI, Math.PI * 2)
      p.closePath()
    },
    contains: (w, h, x, y) => inEllipse(w * 0.9, h * 0.84, x - w * 0.05, y - h * 0.58) || inEllipse(w * 0.6, h * 0.56, x - w * 0.2, y),
    textBox: under,
  },
  {
    // The lead time (up) and process time (down) steps under the map.
    name: `${lib}.timeline`,
    library: lib,
    defaultSize: { w: 320, h: 60 },
    outline(p, w, h) {
      p.moveTo(0, 0)
      for (let i = 0; i < 4; i++) {
        p.lineTo((w * (i * 2 + 1)) / 8, i % 2 ? h : 0)
        p.lineTo((w * (i * 2 + 1)) / 8, i % 2 ? 0 : h)
      }
      p.lineTo(w, h)
    },
    contains: inBox,
    open: true,
    textBox: (w, h) => pad(w, h, 0.02, 0.1),
  },
]

export function registerVsmShapes(): void {
  VSM_SHAPES.forEach(registerShape)
}
