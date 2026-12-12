import { registerShape, type ShapeDefinition } from '../registry'
import { circle, ellipse, inBox, line, pad, rectangle, rounded } from './common'

const lib = 'wireframe'

/** Text to the right of a small control (a checkbox, a radio, a toggle). */
const beside = (w: number, h: number) => ({ x: w + 8, y: -4, w: 200, h: h + 8 })

/** A filled circle in the shape's stroke color. */
function dot(ctx: CanvasRenderingContext2D, x: number, y: number, r: number) {
  ctx.save()
  ctx.fillStyle = ctx.strokeStyle
  circle(ctx, x, y, r, true)
  ctx.restore()
}

/** A down chevron at its center. */
const chevron = (ctx: CanvasRenderingContext2D, x: number, y: number) => line(ctx, [x - 5, y - 2], [x, y + 3], [x + 5, y - 2])

/** The wireframe library: screens and the controls drawn on them, in low fidelity. */
export const WIREFRAME_SHAPES: ShapeDefinition[] = [
  {
    name: `${lib}.desktop`,
    library: lib,
    defaultSize: { w: 800, h: 520 },
    ...rounded(8),
    decorate(ctx, w) {
      line(ctx, [0, 32], [w, 32])
      ;[16, 30, 44].forEach((x) => circle(ctx, x, 16, 4))
      ctx.beginPath()
      ctx.roundRect(64, 8, Math.max(1, w - 80), 16, 8)
      ctx.stroke()
    },
    textBox: (w, h) => ({ x: 16, y: 44, w: Math.max(1, w - 32), h: Math.max(1, h - 56) }),
  },
  {
    name: `${lib}.mobile`,
    library: lib,
    defaultSize: { w: 300, h: 600 },
    ...rounded(32),
    decorate(ctx, w, h) {
      ctx.beginPath()
      ctx.roundRect(w / 2 - 40, 12, 80, 18, 9)
      ctx.stroke()
      line(ctx, [w / 2 - 50, h - 12], [w / 2 + 50, h - 12])
    },
    textBox: (w, h) => ({ x: 16, y: 44, w: Math.max(1, w - 32), h: Math.max(1, h - 72) }),
  },
  {
    name: `${lib}.tablet`,
    library: lib,
    defaultSize: { w: 600, h: 800 },
    ...rounded(24),
    decorate: (ctx, w) => circle(ctx, w / 2, 14, 4),
    textBox: (w, h) => ({ x: 20, y: 32, w: Math.max(1, w - 40), h: Math.max(1, h - 52) }),
  },
  { name: `${lib}.button`, library: lib, defaultSize: { w: 120, h: 40 }, style: { fill: 'blue' }, ...rounded(8), textBox: (w, h) => pad(w, h, 0.06, 0.1) },
  { name: `${lib}.input`, library: lib, defaultSize: { w: 240, h: 40 }, ...rounded(6), textBox: (w, h) => ({ x: 10, y: 4, w: Math.max(1, w - 20), h: Math.max(1, h - 8) }) },
  {
    name: `${lib}.dropdown`,
    library: lib,
    defaultSize: { w: 240, h: 40 },
    ...rounded(6),
    decorate: (ctx, w, h) => chevron(ctx, w - 16, h / 2),
    textBox: (w, h) => ({ x: 10, y: 4, w: Math.max(1, w - 40), h: Math.max(1, h - 8) }),
  },
  {
    name: `${lib}.search`,
    library: lib,
    defaultSize: { w: 240, h: 40 },
    ...rounded(20),
    decorate(ctx, _w, h) {
      circle(ctx, 20, h / 2 - 2, 6)
      line(ctx, [24, h / 2 + 2], [29, h / 2 + 7])
    },
    textBox: (w, h) => ({ x: 36, y: 4, w: Math.max(1, w - 48), h: Math.max(1, h - 8) }),
  },
  {
    name: `${lib}.text-area`,
    library: lib,
    defaultSize: { w: 240, h: 100 },
    ...rounded(6),
    decorate(ctx, w, h) {
      line(ctx, [w - 12, h - 4], [w - 4, h - 12])
      line(ctx, [w - 8, h - 4], [w - 4, h - 8])
    },
    textBox: (w, h) => ({ x: 10, y: 8, w: Math.max(1, w - 20), h: Math.max(1, h - 16) }),
  },
  {
    name: `${lib}.checkbox`,
    library: lib,
    defaultSize: { w: 22, h: 22 },
    ...rounded(4),
    decorate: (ctx, w, h) => line(ctx, [w * 0.25, h * 0.5], [w * 0.43, h * 0.7], [w * 0.75, h * 0.3]),
    textBox: beside,
  },
  { name: `${lib}.radio`, library: lib, defaultSize: { w: 22, h: 22 }, ...ellipse, decorate: (ctx, w, h) => dot(ctx, w / 2, h / 2, Math.min(w, h) * 0.22), textBox: beside },
  {
    name: `${lib}.toggle`,
    library: lib,
    defaultSize: { w: 48, h: 26 },
    ...rounded((_w, h) => h / 2),
    decorate: (ctx, w, h) => dot(ctx, w - h / 2, h / 2, h / 2 - 4),
    textBox: beside,
  },
  {
    name: `${lib}.slider`,
    library: lib,
    defaultSize: { w: 240, h: 24 },
    open: true,
    outline(p, w, h) {
      p.moveTo(0, h / 2)
      p.lineTo(w, h / 2)
    },
    contains: inBox,
    decorate: (ctx, w, h) => dot(ctx, w * 0.6, h / 2, Math.min(h / 2, 10)),
    textBox: (w, h) => ({ x: 0, y: h, w, h: 30 }),
  },
  {
    name: `${lib}.stepper`,
    library: lib,
    defaultSize: { w: 120, h: 40 },
    ...rounded(6),
    decorate(ctx, w, h) {
      line(ctx, [h, 0], [h, h])
      line(ctx, [w - h, 0], [w - h, h])
      line(ctx, [h / 2 - 6, h / 2], [h / 2 + 6, h / 2])
      line(ctx, [w - h / 2 - 6, h / 2], [w - h / 2 + 6, h / 2])
      line(ctx, [w - h / 2, h / 2 - 6], [w - h / 2, h / 2 + 6])
    },
    textBox: (w, h) => ({ x: h, y: 4, w: Math.max(1, w - h * 2), h: Math.max(1, h - 8) }),
  },
  {
    name: `${lib}.progress`,
    library: lib,
    defaultSize: { w: 240, h: 14 },
    ...rounded((_w, h) => h / 2),
    decorate(ctx, w, h) {
      ctx.save()
      ctx.fillStyle = ctx.strokeStyle
      ctx.beginPath()
      ctx.roundRect(0, 0, w * 0.6, h, h / 2)
      ctx.fill()
      ctx.restore()
    },
    textBox: (w, h) => ({ x: 0, y: h + 2, w, h: 28 }),
  },
  {
    name: `${lib}.tabs`,
    library: lib,
    defaultSize: { w: 360, h: 40 },
    open: true,
    outline(p, w, h) {
      p.moveTo(0, h)
      p.lineTo(w, h)
    },
    contains: inBox,
    decorate(ctx, w, h) {
      ctx.save()
      ctx.lineWidth = 3
      line(ctx, [0, h - 1.5], [w / 3, h - 1.5])
      ctx.restore()
    },
    textBox: (w, h) => ({ x: 0, y: 0, w, h }),
  },
  {
    name: `${lib}.avatar`,
    library: lib,
    defaultSize: { w: 48, h: 48 },
    ...ellipse,
    decorate(ctx, w, h) {
      circle(ctx, w / 2, h * 0.4, Math.min(w, h) * 0.16)
      ctx.beginPath()
      ctx.ellipse(w / 2, h * 0.88, w * 0.3, h * 0.22, 0, Math.PI, 0)
      ctx.stroke()
    },
    textBox: (w, h) => ({ x: -40, y: h + 4, w: w + 80, h: 30 }),
  },
  {
    name: `${lib}.image`,
    library: lib,
    defaultSize: { w: 200, h: 140 },
    ...rectangle,
    decorate(ctx, w, h) {
      line(ctx, [0, 0], [w, h])
      line(ctx, [w, 0], [0, h])
    },
    textBox: (w, h) => pad(w, h, 0.2, 0.35),
  },
  {
    name: `${lib}.navbar`,
    library: lib,
    defaultSize: { w: 800, h: 56 },
    ...rectangle,
    decorate(ctx, _w, h) {
      ;[-6, 0, 6].forEach((d) => line(ctx, [16, h / 2 + d], [34, h / 2 + d]))
    },
    textBox: (w, h) => ({ x: 48, y: 4, w: Math.max(1, w - 60), h: Math.max(1, h - 8) }),
  },
  {
    name: `${lib}.list-item`,
    library: lib,
    defaultSize: { w: 320, h: 56 },
    ...rectangle,
    decorate(ctx, w, h) {
      circle(ctx, 28, h / 2, 14)
      line(ctx, [w - 20, h / 2 - 5], [w - 15, h / 2], [w - 20, h / 2 + 5])
    },
    textBox: (w, h) => ({ x: 52, y: 4, w: Math.max(1, w - 80), h: Math.max(1, h - 8) }),
  },
  {
    name: `${lib}.card`,
    library: lib,
    defaultSize: { w: 260, h: 220 },
    ...rounded(8),
    decorate(ctx, w, h) {
      const top = h * 0.5
      line(ctx, [0, top], [w, top])
      line(ctx, [0, 0], [w, top])
      line(ctx, [w, 0], [0, top])
    },
    textBox: (w, h) => ({ x: 12, y: h * 0.5 + 8, w: Math.max(1, w - 24), h: Math.max(1, h * 0.5 - 16) }),
  },
  {
    name: `${lib}.dialog`,
    library: lib,
    defaultSize: { w: 400, h: 240 },
    ...rounded(8),
    decorate(ctx, w) {
      line(ctx, [0, 44], [w, 44])
      line(ctx, [w - 28, 16], [w - 16, 28])
      line(ctx, [w - 16, 16], [w - 28, 28])
    },
    textBox: (w) => ({ x: 16, y: 6, w: Math.max(1, w - 60), h: 32 }),
  },
  {
    name: `${lib}.alert`,
    library: lib,
    defaultSize: { w: 320, h: 56 },
    style: { fill: 'cyan' },
    ...rounded(8),
    decorate(ctx, _w, h) {
      circle(ctx, 24, h / 2, 9)
      line(ctx, [24, h / 2 - 1], [24, h / 2 + 5])
      dot(ctx, 24, h / 2 - 4.5, 1.2)
    },
    textBox: (w, h) => ({ x: 44, y: 4, w: Math.max(1, w - 56), h: Math.max(1, h - 8) }),
  },
  { name: `${lib}.chip`, library: lib, defaultSize: { w: 90, h: 30 }, ...rounded((_w, h) => h / 2), textBox: (w, h) => pad(w, h, 0.1, 0.05) },
  {
    name: `${lib}.pagination`,
    library: lib,
    defaultSize: { w: 220, h: 36 },
    open: true,
    outline: (p, w, h) => p.rect(0, 0, w, h),
    contains: inBox,
    decorate(ctx, w, h) {
      const n = 5
      for (let i = 1; i < n; i++) line(ctx, [(w * i) / n, 0], [(w * i) / n, h])
    },
    textBox: (w, h) => ({ x: 0, y: h + 2, w, h: 28 }),
  },
  {
    name: `${lib}.calendar`,
    library: lib,
    defaultSize: { w: 280, h: 260 },
    ...rounded(8),
    decorate(ctx, w, h) {
      const top = 40
      line(ctx, [0, top], [w, top])
      for (let r = 1; r < 6; r++) line(ctx, [0, top + ((h - top) * r) / 6], [w, top + ((h - top) * r) / 6])
      for (let c = 1; c < 7; c++) line(ctx, [(w * c) / 7, top], [(w * c) / 7, h])
    },
    textBox: (w) => ({ x: 12, y: 4, w: Math.max(1, w - 24), h: 32 }),
  },
]

export function registerWireframeShapes(): void {
  WIREFRAME_SHAPES.forEach(registerShape)
}
