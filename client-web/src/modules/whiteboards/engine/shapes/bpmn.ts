import { registerShape, type ShapeDefinition } from '../registry'
import { circle, diamond, ellipse, fractions, inBox, inRounded, line, pad, rectangle, rounded, under } from './common'

const lib = 'bpmn'

const event = { defaultSize: { w: 50, h: 50 }, ...ellipse, textBox: under }
const gateway = { defaultSize: { w: 60, h: 60 }, ...diamond, textBox: under }

/** An envelope in a box at (x, y), w by h; filled for a message sent (a throw event, a send task). */
function envelope(ctx: CanvasRenderingContext2D, x: number, y: number, w: number, h: number, filled = false) {
  if (filled) {
    ctx.save()
    ctx.fillStyle = ctx.strokeStyle
    ctx.fillRect(x, y, w, h)
    ctx.strokeStyle = 'white'
    line(ctx, [x, y], [x + w / 2, y + h * 0.55], [x + w, y])
    ctx.restore()
    return
  }
  ctx.strokeRect(x, y, w, h)
  line(ctx, [x, y], [x + w / 2, y + h * 0.55], [x + w, y])
}

/** A clock face at its center, radius r. */
function clock(ctx: CanvasRenderingContext2D, cx: number, cy: number, r: number) {
  circle(ctx, cx, cy, r)
  line(ctx, [cx, cy - r * 0.7], [cx, cy], [cx + r * 0.5, cy + r * 0.2])
}

/** A task with its type's marker in the top left corner. */
function task(name: string, marker: (ctx: CanvasRenderingContext2D) => void): ShapeDefinition {
  return {
    name: `${lib}.${name}`,
    library: lib,
    defaultSize: { w: 160, h: 90 },
    ...rounded(10),
    decorate(ctx) {
      ctx.save()
      ctx.lineWidth = 1.5
      marker(ctx)
      ctx.restore()
    },
    textBox: (w, h) => ({ x: w * 0.08, y: 26, w: w * 0.84, h: Math.max(1, h - 34) }),
  }
}

/** An event: thin ring to start, double to catch or throw in between, thick to end; its marker in the middle. */
function markedEvent(name: string, ring: 'start' | 'intermediate' | 'end', marker: (ctx: CanvasRenderingContext2D, w: number, h: number) => void): ShapeDefinition {
  const stroke = { start: 'green', intermediate: 'orange', end: 'red' }[ring]
  return {
    name: `${lib}.${name}`,
    library: lib,
    style: { stroke },
    ...event,
    decorate(ctx, w, h) {
      const r = Math.min(w, h) / 2
      if (ring === 'intermediate') circle(ctx, w / 2, h / 2, r - 4)
      if (ring === 'end') {
        ctx.lineWidth = 4
        circle(ctx, w / 2, h / 2, r - 2)
      }
      ctx.lineWidth = 1.5
      marker(ctx, w, h)
    },
  }
}

const mail = (filled: boolean) => (ctx: CanvasRenderingContext2D, w: number, h: number) => envelope(ctx, w * 0.3, h * 0.36, w * 0.4, h * 0.28, filled)
const timer = (ctx: CanvasRenderingContext2D, w: number, h: number) => clock(ctx, w / 2, h / 2, Math.min(w, h) * 0.26)
const signal = (ctx: CanvasRenderingContext2D, w: number, h: number) => line(ctx, [w / 2, h * 0.28], [w * 0.72, h * 0.66], [w * 0.28, h * 0.66], [w / 2, h * 0.28])

/** The BPMN library: activities, events, gateways and data; pools and lanes are the swimlane type. */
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
  task('user-task', (ctx) => {
    circle(ctx, 17, 13, 4)
    ctx.beginPath()
    ctx.arc(17, 26, 8, Math.PI, 0)
    ctx.stroke()
  }),
  task('service-task', (ctx) => {
    circle(ctx, 17, 17, 6)
    circle(ctx, 17, 17, 2.5)
    for (let i = 0; i < 8; i++) {
      const a = (i * Math.PI) / 4
      line(ctx, [17 + Math.cos(a) * 6, 17 + Math.sin(a) * 6], [17 + Math.cos(a) * 9, 17 + Math.sin(a) * 9])
    }
  }),
  task('script-task', (ctx) => {
    line(ctx, [11, 8], [23, 8], [20, 17], [23, 26], [11, 26], [14, 17], [11, 8])
    line(ctx, [14, 12], [20, 12])
    line(ctx, [15, 17], [20, 17])
    line(ctx, [14, 22], [19, 22])
  }),
  task('send-task', (ctx) => envelope(ctx, 9, 11, 18, 12, true)),
  task('receive-task', (ctx) => envelope(ctx, 9, 11, 18, 12)),
  task('manual-task', (ctx) => {
    ctx.strokeRect(9, 14, 16, 10)
    line(ctx, [12, 14], [12, 9], [15, 9], [15, 14])
    line(ctx, [18, 14], [18, 10])
    line(ctx, [21, 14], [21, 11])
  }),
  task('business-rule-task', (ctx) => {
    ctx.strokeRect(9, 9, 18, 14)
    line(ctx, [9, 13], [27, 13])
    line(ctx, [9, 18], [27, 18])
    line(ctx, [14, 13], [14, 23])
  }),
  {
    name: `${lib}.call-activity`,
    library: lib,
    defaultSize: { w: 160, h: 90 },
    ...rounded(10),
    decorate(ctx, w, h) {
      ctx.lineWidth = 4
      ctx.beginPath()
      ctx.roundRect(0, 0, w, h, 10)
      ctx.stroke()
    },
    textBox: (w, h) => pad(w, h, 0.08, 0.1),
  },
  {
    name: `${lib}.transaction`,
    library: lib,
    defaultSize: { w: 180, h: 110 },
    ...rounded(10),
    decorate(ctx, w, h) {
      ctx.beginPath()
      ctx.roundRect(4, 4, Math.max(1, w - 8), Math.max(1, h - 8), 7)
      ctx.stroke()
    },
    textBox: (w, h) => pad(w, h, 0.08, 0.1),
  },
  {
    name: `${lib}.event-subprocess`,
    library: lib,
    defaultSize: { w: 180, h: 110 },
    dashed: true,
    ...rounded(10),
    textBox: (w, h) => pad(w, h, 0.08, 0.1),
  },
  markedEvent('message-start-event', 'start', mail(false)),
  markedEvent('timer-start-event', 'start', timer),
  markedEvent('signal-start-event', 'start', signal),
  markedEvent('message-intermediate-event', 'intermediate', mail(false)),
  markedEvent('timer-intermediate-event', 'intermediate', timer),
  markedEvent('message-end-event', 'end', mail(true)),
  markedEvent('error-end-event', 'end', (ctx, w, h) => line(ctx, [w * 0.3, h * 0.68], [w * 0.42, h * 0.3], [w * 0.56, h * 0.56], [w * 0.7, h * 0.32])),
  markedEvent('terminate-end-event', 'end', (ctx, w, h) => {
    ctx.fillStyle = ctx.strokeStyle
    circle(ctx, w / 2, h / 2, Math.min(w, h) * 0.26, true)
  }),
  {
    name: `${lib}.gateway-complex`,
    library: lib,
    ...gateway,
    decorate(ctx, w, h) {
      ctx.lineWidth = 3
      line(ctx, [w / 2, h * 0.3], [w / 2, h * 0.7])
      line(ctx, [w * 0.3, h / 2], [w * 0.7, h / 2])
      line(ctx, [w * 0.36, h * 0.36], [w * 0.64, h * 0.64])
      line(ctx, [w * 0.64, h * 0.36], [w * 0.36, h * 0.64])
    },
  },
  ...(['data-input', 'data-output'] as const).map(
    (kind): ShapeDefinition => ({
      name: `${lib}.${kind}`,
      library: lib,
      defaultSize: { w: 50, h: 65 },
      ...fractions([[0, 0], [0.7, 0], [1, 0.25], [1, 1], [0, 1]]),
      decorate(ctx, w, h) {
        line(ctx, [w * 0.7, 0], [w * 0.7, h * 0.25], [w, h * 0.25])
        // The arrow in the top left: hollow for an input, filled for an output.
        ctx.beginPath()
        const pts: [number, number][] = [[6, 9], [13, 9], [13, 5], [21, 12], [13, 19], [13, 15], [6, 15]]
        pts.forEach(([x, y], i) => (i ? ctx.lineTo(x, y) : ctx.moveTo(x, y)))
        ctx.closePath()
        if (kind === 'data-output') {
          ctx.fillStyle = ctx.strokeStyle
          ctx.fill()
        } else ctx.stroke()
      },
      textBox: under,
    }),
  ),
  {
    name: `${lib}.message`,
    library: lib,
    defaultSize: { w: 60, h: 40 },
    ...rectangle,
    decorate: (ctx, w, h) => line(ctx, [0, 0], [w / 2, h * 0.55], [w, 0]),
    textBox: under,
  },
]

export function registerBpmnShapes(): void {
  BPMN_SHAPES.forEach(registerShape)
}
