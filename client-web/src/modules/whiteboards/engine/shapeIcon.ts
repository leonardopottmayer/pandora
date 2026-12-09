import { shapeOf } from './registry'

/**
 * Draws a shape's outline and marks, fitted into a square of `size` CSS pixels, in `color` (spec Q7 D4): the toolbar
 * and the shapes panel show the shapes as the engine draws them.
 */
export function drawShapeIcon(canvas: HTMLCanvasElement, name: string, size: number, color: string, family: string): void {
  const definition = shapeOf(name)
  const ratio = window.devicePixelRatio || 1
  canvas.width = canvas.height = Math.round(size * ratio)
  const ctx = canvas.getContext('2d')
  if (!ctx || !definition) return
  const { w, h } = definition.defaultSize ?? { w: 160, h: 100 }
  const k = (size - 3) / Math.max(w, h)
  ctx.scale(ratio, ratio)
  ctx.translate((size - w * k) / 2, (size - h * k) / 2)
  ctx.scale(k, k)
  ctx.strokeStyle = ctx.fillStyle = color
  ctx.lineWidth = 1.4 / k
  ctx.lineJoin = 'round'
  if (definition.dashed) ctx.setLineDash([3 / k, 2 / k])
  ctx.beginPath()
  definition.outline(ctx, w, h)
  if (definition.style?.fill === 'black') ctx.fill()
  ctx.stroke()
  ctx.setLineDash([])
  definition.decorate?.(ctx, w, h, family)
}
