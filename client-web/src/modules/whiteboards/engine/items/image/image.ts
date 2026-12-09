import { registerItemType, type ItemTypeDefinition } from '../../registry'

export const imageType: ItemTypeDefinition = {
  type: 'image',
  defaultSize: { w: 400, h: 300 },
  create: () => ({ image: '', name: '' }),
  draw(item, env) {
    const { ctx } = env
    const bitmap = typeof item.image === 'string' && item.image ? env.images.get(item.image, Math.max(item.w, item.h) * env.zoom * env.dpr) : 'broken'
    if (bitmap && bitmap !== 'broken') {
      ctx.drawImage(bitmap as CanvasImageSource, 0, 0, item.w, item.h)
      return
    }
    ctx.fillStyle = env.host.color('muted')
    ctx.globalAlpha = 0.25
    ctx.fillRect(0, 0, item.w, item.h)
    ctx.globalAlpha = 1
    if (bitmap !== 'broken') return
    // A missing image: a picture icon in the middle (spec Q5).
    const s = Math.min(item.w, item.h, 48 / env.zoom) / 2
    const cx = item.w / 2
    const cy = item.h / 2
    ctx.strokeStyle = env.host.color('muted')
    ctx.lineWidth = 2 / env.zoom
    ctx.strokeRect(cx - s, cy - s * 0.75, s * 2, s * 1.5)
    ctx.beginPath()
    ctx.moveTo(cx - s, cy + s * 0.5)
    ctx.lineTo(cx - s * 0.3, cy - s * 0.1)
    ctx.lineTo(cx + s * 0.2, cy + s * 0.3)
    ctx.lineTo(cx + s * 0.5, cy)
    ctx.lineTo(cx + s, cy + s * 0.5)
    ctx.stroke()
  },
  hitTest: (item, p, tolerance) => p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance,
  textBox: () => null,
  styles: [],
  connectable: true,
  keepRatio: true,
}

export const registerImage = (): void => registerItemType(imageType)
