import { registerItemType, shapeOf, type ItemTypeDefinition } from '../registry'
import { drawText, fillWith } from './drawText'

/** The stroke widths, in board units. */
const WIDTHS: Record<string, number> = { s: 1, m: 2, l: 4 }
const DASHES: Record<string, number[]> = { solid: [], dashed: [8, 6], dotted: [2, 4] }

/** A shape from a pack (`data.shape`, as `basic.rectangle`) with text inside; an unknown shape draws as a dashed box. */
export const shapeType: ItemTypeDefinition = {
  type: 'shape',
  styles: ['fill', 'fillOpacity', 'stroke', 'strokeWidth', 'dash', 'fontSize', 'font', 'align', 'valign'],
  defaultSize: { w: 160, h: 100 },
  create: ({ shape, style }) => {
    const name = shape ?? 'basic.rectangle'
    const own = style ?? shapeOf(name)?.style
    return { shape: name, style: { fill: own?.fill ?? 'white', stroke: own?.stroke ?? 'gray' }, text: [] }
  },
  draw(item, env) {
    const { ctx } = env
    const style = item.data.style ?? {}
    const definition = shapeOf(item.data.shape)
    const stroke = env.host.color(typeof style.stroke === 'string' ? style.stroke : 'gray')
    const width = WIDTHS[String(style.strokeWidth)] ?? WIDTHS.m
    ctx.beginPath()
    if (definition) definition.outline(ctx, item.w, item.h)
    else ctx.rect(0, 0, item.w, item.h)
    if (!definition?.open) {
      fillWith(item, env, style.fill ?? 'white')
    }
    // A hairline under 2 px on screen is noise when zoomed out.
    if (!env.lod || width * env.zoom >= 2) {
      ctx.lineWidth = width
      ctx.lineJoin = 'round'
      ctx.strokeStyle = stroke
      const dash = DASHES[String(style.dash)] ?? (!definition || definition.dashed ? DASHES.dashed : DASHES.solid)
      ctx.setLineDash(dash.map((d) => d * Math.max(1, width / 2)))
      ctx.stroke()
      ctx.setLineDash([])
      if (definition?.decorate) {
        ctx.save()
        ctx.fillStyle = stroke
        ctx.lineWidth = width
        definition.decorate(ctx, item.w, item.h, env.host.fontFamily)
        ctx.restore()
      }
    }
    // Open shapes, and those whose text sits under them (a BPMN event), put it on the board's background.
    const box = shapeType.textBox(item)!
    drawText(item, box, definition?.open || box.y >= item.h ? 'canvas' : (style.fill ?? 'white'), env)
  },
  hitTest(item, p, tolerance) {
    const definition = shapeOf(item.data.shape)
    if (!definition) return p.x >= 0 && p.y >= 0 && p.x <= item.w && p.y <= item.h
    // Near the outline counts too, so thin shapes stay easy to grab.
    return definition.contains(item.w, item.h, p.x, p.y) || definition.contains(item.w + tolerance * 2, item.h + tolerance * 2, p.x + tolerance, p.y + tolerance)
  },
  textBox: (item) => {
    const definition = shapeOf(item.data.shape)
    return definition ? definition.textBox(item.w, item.h) : { x: 8, y: 8, w: Math.max(1, item.w - 16), h: Math.max(1, item.h - 16) }
  },
}

export const registerShapeType = (): void => registerItemType(shapeType)
