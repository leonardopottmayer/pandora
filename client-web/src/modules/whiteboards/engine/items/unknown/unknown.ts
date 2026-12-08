import { registerFallbackType, type ItemTypeDefinition } from '../../registry'

/**
 * An item of a type this engine does not know (a newer version, a future plugin): a dashed box with the type's
 * name. It can be moved, resized and deleted; every field it has is saved back untouched (spec §4).
 */
export const unknownType: ItemTypeDefinition = {
  type: '__unknown__',
  defaultSize: { w: 160, h: 100 },
  create: () => ({}),
  draw(item, env) {
    const { ctx } = env
    ctx.strokeStyle = env.host.color('muted')
    ctx.lineWidth = 1.5
    ctx.setLineDash([8, 6])
    ctx.strokeRect(0, 0, item.w, item.h)
    ctx.setLineDash([])
    if (env.lod) return
    ctx.fillStyle = env.host.color('muted')
    ctx.font = `13px ${env.host.fontFamily}`
    ctx.textAlign = 'center'
    ctx.textBaseline = 'middle'
    ctx.fillText(item.type, item.w / 2, item.h / 2)
  },
  hitTest: (item, p) => p.x >= 0 && p.y >= 0 && p.x <= item.w && p.y <= item.h,
  textBox: () => null,
  styles: [],
}

export const registerUnknown = (): void => registerFallbackType(unknownType)
