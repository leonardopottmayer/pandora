import { registerItemType, type ItemTypeDefinition } from '../../registry'
import { drawText } from '../drawText'

const PADDING = 16

export const stickyType: ItemTypeDefinition = {
  type: 'sticky',
  defaultSize: { w: 200, h: 200 },
  create: () => ({ style: { fill: 'yellow', fontSize: 'm' }, text: [] }),
  draw(item, env) {
    const { ctx } = env
    const style = (item.style ?? {}) as { fill?: string }
    if (!env.lod) {
      ctx.shadowColor = 'rgba(0, 0, 0, 0.18)'
      ctx.shadowBlur = 8
      ctx.shadowOffsetY = 3
    }
    ctx.fillStyle = env.host.color(style.fill ?? 'yellow')
    ctx.fillRect(0, 0, item.w, item.h)
    ctx.shadowColor = 'transparent'
    ctx.shadowBlur = 0
    ctx.shadowOffsetY = 0
    drawText(item, stickyType.textBox(item)!, style.fill ?? 'yellow', env)
  },
  hitTest: (item, p, tolerance) => p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance,
  textBox: (item) => ({ x: PADDING, y: PADDING, w: Math.max(1, item.w - PADDING * 2), h: Math.max(1, item.h - PADDING * 2) }),
  styles: ['fill', 'fontSize', 'align'],
  connectable: true,
}

export const registerSticky = (): void => registerItemType(stickyType)
