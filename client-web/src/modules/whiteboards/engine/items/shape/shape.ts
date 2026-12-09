import type { BoardItem, RichText } from '../../model'
import { registerItemType, shapeOf, type ItemTypeDefinition, type TextSlot } from '../../registry'
import { drawText, fillWith } from '../drawText'
import { sectionLines } from '../../shapes/common'

const STROKE = 2

/** A shape's sections laid out for its size (spec Q7 D1); none for a shape without sections or unknown. */
export const shapeSections = (item: BoardItem): TextSlot[] =>
  shapeOf(item.shape)?.sections?.map((s) => ({ key: s.key, box: s.box(item.w, item.h, sectionLines(item)) })) ?? []

/** A section's text as stored. */
export const sectionText = (item: BoardItem, key: string): RichText | undefined =>
  (item.sections as Record<string, RichText> | undefined)?.[key]

export const shapeType: ItemTypeDefinition = {
  type: 'shape',
  defaultSize: { w: 160, h: 100 },
  create: ({ shape }) => {
    const name = shape ?? 'basic.rectangle'
    const style = shapeOf(name)?.style
    return { shape: name, style: { fill: style?.fill ?? 'white', stroke: style?.stroke ?? 'gray', fontSize: 'm' }, text: [] }
  },
  draw(item, env) {
    const { ctx } = env
    const style = (item.style ?? {}) as { fill?: string; stroke?: string }
    const definition = shapeOf(item.shape)
    const stroke = env.host.color(style.stroke ?? 'gray')
    // Drawn on the context itself, not a Path2D, so the SVG export (export/svgContext.ts) sees the outline.
    ctx.beginPath()
    if (definition) definition.outline(ctx, item.w, item.h)
    else ctx.rect(0, 0, item.w, item.h)
    if (!definition?.open) fillWith(item, env, style.fill ?? 'white')
    // A hairline under 2 px on screen is noise when zoomed out.
    if (!env.lod || STROKE * env.zoom >= 2) {
      ctx.lineWidth = STROKE
      ctx.lineJoin = 'round'
      ctx.strokeStyle = stroke
      if (!definition || definition.dashed) ctx.setLineDash([6, 4])
      ctx.stroke()
      ctx.setLineDash([])
      if (definition?.decorate) {
        ctx.save()
        ctx.fillStyle = stroke
        definition.decorate(ctx, item.w, item.h, env.host.fontFamily, sectionLines(item))
        ctx.restore()
      }
    }
    // Open shapes, and those whose text sits under them (a BPMN event), put it on the board's background.
    const box = shapeType.textBox(item)!
    const fill = definition?.open || box.y >= item.h ? 'canvas' : (style.fill ?? 'white')
    drawText(item, box, fill, env)
    // Sections read as lists (attributes, methods): from the left, whatever the main text's alignment.
    const left = { ...item, style: { ...(item.style as object), align: 'left' } }
    for (const s of shapeSections(item)) drawText(left, s.box, fill, env, sectionText(item, s.key), true)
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
  sections: shapeSections,
  styles: ['fill', 'fillOpacity', 'stroke', 'fontSize', 'font', 'align', 'valign'],
  connectable: true,
}

export const registerShapeType = (): void => registerItemType(shapeType)
