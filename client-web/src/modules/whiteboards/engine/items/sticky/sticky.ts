import { registerItemType, type ItemTypeDefinition } from '../../registry'
import { drawText, fillWith } from '../drawText'

const PADDING = 16

export const stickyType: ItemTypeDefinition = {
  type: 'sticky',
  defaultSize: { w: 200, h: 200 },
  // The text shrinks to fit the note (W1 D3).
  create: () => ({ style: { fill: 'yellow', fontSize: 'auto' }, text: [] }),
  draw(item, env) {
    const { ctx } = env
    const style = (item.style ?? {}) as { fill?: string }
    if (!env.lod) {
      ctx.shadowColor = 'rgba(0, 0, 0, 0.18)'
      ctx.shadowBlur = 8
      ctx.shadowOffsetY = 3
    }
    fillWith(item, env, style.fill ?? 'yellow', { x: 0, y: 0, w: item.w, h: item.h })
    ctx.shadowColor = 'transparent'
    ctx.shadowBlur = 0
    ctx.shadowOffsetY = 0
    drawText(item, stickyType.textBox(item)!, style.fill ?? 'yellow', env)
  },
  hitTest: (item, p, tolerance) => p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance,
  textBox: (item) => ({ x: PADDING, y: PADDING, w: Math.max(1, item.w - PADDING * 2), h: Math.max(1, item.h - PADDING * 2) }),
  styles: ['fill', 'fillOpacity', 'fontSize', 'font', 'align', 'valign'],
  connectable: true,
}

export const registerSticky = (): void => registerItemType(stickyType)
