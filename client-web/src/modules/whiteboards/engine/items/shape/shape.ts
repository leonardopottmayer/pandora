import { registerItemType, shapeOf, type ItemTypeDefinition } from '../../registry'
import { drawText } from '../drawText'

const STROKE = 2

export const shapeType: ItemTypeDefinition = {
  type: 'shape',
  defaultSize: { w: 160, h: 100 },
  create: ({ shape }) => ({ shape: shape ?? 'basic.rectangle', style: { fill: 'white', stroke: 'gray', fontSize: 'm' }, text: [] }),
  draw(item, env) {
    const { ctx } = env
    const style = (item.style ?? {}) as { fill?: string; stroke?: string }
    const definition = shapeOf(item.shape)
    // Drawn on the context itself, not a Path2D, so the SVG export (export/svgContext.ts) sees the outline.
    ctx.beginPath()
    if (definition) definition.outline(ctx, item.w, item.h)
    else ctx.rect(0, 0, item.w, item.h)
    ctx.fillStyle = env.host.color(style.fill ?? 'white')
    ctx.fill()
    // A hairline under 2 px on screen is noise when zoomed out.
    if (!env.lod || STROKE * env.zoom >= 2) {
      ctx.lineWidth = STROKE
      ctx.lineJoin = 'round'
      ctx.strokeStyle = env.host.color(style.stroke ?? 'gray')
      if (!definition) ctx.setLineDash([6, 4])
      ctx.stroke()
      ctx.setLineDash([])
    }
    drawText(item, shapeType.textBox(item)!, style.fill ?? 'white', env)
  },
  hitTest(item, p, tolerance) {
    const definition = shapeOf(item.shape)
    if (!definition) return p.x >= 0 && p.y >= 0 && p.x <= item.w && p.y <= item.h
    // Near the outline counts too, so thin shapes stay easy to grab.
    return (
      definition.contains(item.w, item.h, p.x, p.y) ||
      definition.contains(item.w + tolerance * 2, item.h + tolerance * 2, p.x + tolerance, p.y + tolerance)
    )
  },
  textBox: (item) => {
    const definition = shapeOf(item.shape)
    return definition ? definition.textBox(item.w, item.h) : { x: 8, y: 8, w: Math.max(1, item.w - 16), h: Math.max(1, item.h - 16) }
  },
  styles: ['fill', 'stroke', 'fontSize', 'align'],
  connectable: true,
}

export const registerShapeType = (): void => registerItemType(shapeType)
