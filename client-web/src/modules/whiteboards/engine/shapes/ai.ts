import { registerShape, type ShapeDefinition } from '../registry'
import { circle, fractions, line, rounded } from './common'
import { FLOWCHART_SHAPES } from './flowchart'

const lib = 'ai'

/** The mark's square, at the shape's top left. */
const M = 18
const AT = 10

/** The text beside the mark. */
const besideMark = (w: number, h: number) => ({ x: AT + M + 6, y: 6, w: Math.max(1, w - AT - M - 12), h: Math.max(1, h - 12) })

/** The AI agents library (W4): an agent and what it works with, each with its mark at the top left. */
export const AI_SHAPES: ShapeDefinition[] = [
  {
    // A robot's face.
    name: `${lib}.agent`,
    library: lib,
    defaultSize: { w: 170, h: 80 },
    style: { fill: 'purple' },
    ...rounded(16),
    decorate(ctx) {
      ctx.lineWidth = 1.6
      ctx.beginPath()
      ctx.roundRect(AT, AT + 4, M, M - 4, 3)
      ctx.stroke()
      line(ctx, [AT + M / 2, AT + 4], [AT + M / 2, AT])
      circle(ctx, AT + M * 0.32, AT + M * 0.6, 1.8, true)
      circle(ctx, AT + M * 0.68, AT + M * 0.6, 1.8, true)
    },
    textBox: besideMark,
  },
  {
    // A sparkle: a four-pointed star.
    name: `${lib}.model`,
    library: lib,
    defaultSize: { w: 170, h: 80 },
    style: { fill: 'blue' },
    ...fractions([[0.12, 0], [0.88, 0], [1, 0.5], [0.88, 1], [0.12, 1], [0, 0.5]]),
    decorate(ctx, w, h) {
      const cx = w * 0.12 + M / 2
      const cy = h / 2
      const s = M / 2
      ctx.beginPath()
      ctx.moveTo(cx, cy - s)
      ctx.quadraticCurveTo(cx, cy, cx + s, cy)
      ctx.quadraticCurveTo(cx, cy, cx, cy + s)
      ctx.quadraticCurveTo(cx, cy, cx - s, cy)
      ctx.quadraticCurveTo(cx, cy, cx, cy - s)
      ctx.fill()
    },
    textBox: (w, h) => ({ x: w * 0.12 + M + 6, y: 6, w: Math.max(1, w * 0.76 - M - 6), h: Math.max(1, h - 12) }),
  },
  {
    // Stacked cards.
    name: `${lib}.memory`,
    library: lib,
    defaultSize: { w: 170, h: 80 },
    style: { fill: 'green' },
    ...rounded(6),
    decorate(ctx) {
      ctx.lineWidth = 1.6
      for (let i = 0; i < 3; i++) {
        ctx.beginPath()
        ctx.roundRect(AT + i * 3, AT + 6 - i * 3, M - 6, M - 6, 2)
        ctx.stroke()
      }
    },
    textBox: besideMark,
  },
  {
    // A speech bubble with a prompt's chevron.
    name: `${lib}.prompt`,
    library: lib,
    defaultSize: { w: 170, h: 90 },
    style: { fill: 'yellow' },
    ...fractions([[0, 0], [1, 0], [1, 0.8], [0.3, 0.8], [0.15, 1], [0.18, 0.8], [0, 0.8]]),
    decorate(ctx) {
      ctx.lineWidth = 2
      line(ctx, [AT, AT], [AT + 7, AT + 6], [AT, AT + 12])
      line(ctx, [AT + 10, AT + 12], [AT + M, AT + 12])
    },
    textBox: (w, h) => ({ x: AT + M + 6, y: 6, w: Math.max(1, w - AT - M - 12), h: Math.max(1, h * 0.8 - 12) }),
  },
  {
    // A wrench.
    name: `${lib}.tool`,
    library: lib,
    defaultSize: { w: 170, h: 80 },
    style: { fill: 'orange' },
    ...rounded(10),
    decorate(ctx) {
      ctx.lineWidth = 3.2
      ctx.lineCap = 'round'
      line(ctx, [AT + 3, AT + M - 3], [AT + M * 0.6, AT + M * 0.4])
      ctx.lineWidth = 2
      ctx.beginPath()
      ctx.arc(AT + M * 0.7, AT + M * 0.3, M * 0.28, Math.PI * 0.95, Math.PI * 2.55)
      ctx.stroke()
    },
    textBox: besideMark,
  },
  {
    // A database with a few vectors' dots.
    ...FLOWCHART_SHAPES.find((s) => s.name === 'flowchart.database')!,
    name: `${lib}.vector-store`,
    library: lib,
    defaultSize: { w: 130, h: 110 },
    style: { fill: 'cyan' },
    decorate(ctx, w, h) {
      FLOWCHART_SHAPES.find((s) => s.name === 'flowchart.database')!.decorate?.(ctx, w, h, '')
      for (const [fx, fy] of [[0.36, 0.12], [0.5, 0.1], [0.64, 0.13]]) circle(ctx, w * fx, h * fy, 2.4, true)
    },
  },
]

export function registerAiShapes(): void {
  AI_SHAPES.forEach(registerShape)
}
