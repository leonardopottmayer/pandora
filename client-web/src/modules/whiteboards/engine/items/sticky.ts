import { registerItemType, type ItemTypeDefinition } from '../registry'
import { drawText, fillWith } from './drawText'

const PADDING = 16

export const stickyType: ItemTypeDefinition = {
  type: 'sticky',
  styles: ['fill', 'fontSize', 'fontAuto', 'font', 'align', 'valign'],
  defaultSize: { w: 200, h: 200 },
  // The text shrinks to fit the note.
  create: () => ({ style: { fill: 'yellow', fontSize: 'auto' }, text: [] }),
  draw(item, env) {
    const { ctx } = env
    const fill = item.data.style?.fill ?? 'yellow'
    if (!env.lod) {
      ctx.shadowColor = 'rgba(0, 0, 0, 0.18)'
      ctx.shadowBlur = 8
      ctx.shadowOffsetY = 3
    }
    fillWith(item, env, fill, { x: 0, y: 0, w: item.w, h: item.h })
    ctx.shadowColor = 'transparent'
    ctx.shadowBlur = 0
    ctx.shadowOffsetY = 0
    drawText(item, stickyType.textBox(item)!, fill, env)
  },
  hitTest: (item, p, tolerance) => p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance,
  textBox: (item) => ({ x: PADDING, y: PADDING, w: Math.max(1, item.w - PADDING * 2), h: Math.max(1, item.h - PADDING * 2) }),
}

export const registerSticky = (): void => registerItemType(stickyType)
