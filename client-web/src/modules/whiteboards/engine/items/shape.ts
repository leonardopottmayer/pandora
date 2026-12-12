import type { BoardItem, ItemData } from '../model'
import type { RichText } from '../text'
import { registerItemType, shapeOf, type ItemTypeDefinition, type ShapeDefinition, type TextFit, type TextSlot } from '../registry'
import { drawText, fillWith, textLayout } from './drawText'

/** The stroke widths, in board units. */
const WIDTHS: Record<string, number> = { s: 1, m: 2, l: 4 }
const DASHES: Record<string, number[]> = { solid: [], dashed: [8, 6], dotted: [2, 4] }

type Sections = Record<string, RichText>

const sectionsOf = (item: BoardItem): Sections => (item.data.sections && typeof item.data.sections === 'object' ? (item.data.sections as Sections) : {})

/** The item with a section's text as its text, left-aligned (members of a class read down a column), to lay it out and draw it. */
const withText = (item: BoardItem, text: RichText | undefined): BoardItem => ({
  ...item,
  data: { ...item.data, text, style: { ...item.data.style, align: 'left' } },
})

/** How many lines each section's text takes, so compartments share the height by content. */
function sectionLines(item: BoardItem, definition: ShapeDefinition, fit: TextFit): Record<string, number> {
  const texts = sectionsOf(item)
  return Object.fromEntries(
    (definition.sections ?? []).map(({ key, box }) => {
      const { w } = box(item.w, item.h)
      return [key, textLayout(withText(item, texts[key]), { x: 0, y: 0, w, h: Infinity }, fit.layout, fit.measure, fit.family).lines.length]
    }),
  )
}

/** The main text and each compartment's, in the item's frame. */
function slotsOf(item: BoardItem, fit: TextFit): TextSlot[] {
  const definition = shapeOf(item.data.shape)
  if (!definition?.sections) return []
  const lines = sectionLines(item, definition, fit)
  return [
    { key: 'text', box: definition.textBox(item.w, item.h) },
    ...definition.sections.map(({ key, box }) => ({ key, box: box(item.w, item.h, lines) })),
  ]
}

/**
 * A shape from a pack (`data.shape`, as `basic.rectangle`) with text inside; an unknown shape draws as a dashed box.
 * A shape with compartments (a UML class) keeps each one's text in `data.sections`, edited on its own.
 */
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
        const fit = { layout: env.layout, measure: env.measure, family: env.host.fontFamily }
        definition.decorate(ctx, item.w, item.h, env.host.fontFamily, definition.sections && sectionLines(item, definition, fit))
        ctx.restore()
      }
    }
    if (definition?.sections) {
      const texts = sectionsOf(item)
      const fit = { layout: env.layout, measure: env.measure, family: env.host.fontFamily }
      for (const slot of slotsOf(item, fit).slice(1)) if (texts[slot.key]?.length) drawText(withText(item, texts[slot.key]), slot.box, style.fill ?? 'white', env, true)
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
  slots: slotsOf,
  slotText: (item, key) => (key === 'text' ? item.data.text : sectionsOf(item)[key]),
  withSlotText(item, key, text) {
    if (key === 'text') return { ...item.data, text }
    const sections = { ...sectionsOf(item) }
    if (text.length) sections[key] = text
    else delete sections[key]
    const data: ItemData = { ...item.data, sections }
    if (!Object.keys(sections).length) delete data.sections
    return data
  },
  textBox: (item) => {
    const definition = shapeOf(item.data.shape)
    return definition ? definition.textBox(item.w, item.h) : { x: 8, y: 8, w: Math.max(1, item.w - 16), h: Math.max(1, item.h - 16) }
  },
}

export const registerShapeType = (): void => registerItemType(shapeType)
