import { union, type Rect } from './geometry'
import type { EngineHost } from './host'
import { parseDocument, type BoardDocument, type BoardItem } from './model'
import { canvasMeasure, drawItem } from './renderer'
import { TextLayoutCache } from './textLayout'
import { ItemStore } from './store'
import { registerBuiltins } from './builtins'
import { itemType, type ImageSource } from './registry'
import { foreignKeysOf } from './items/dbtable'
import { PatchItems } from './commands'
import { treeMoves } from './tree'

const MARGIN = 40
const MAX_SIDE = 2048

/**
 * The board drawn whole on a canvas, the picture the web keeps of it (its thumbnail, what an agent sees): at most
 * 2048 px a side and never above 100%, on the host's canvas color. Null when the board is empty.
 */
export function boardPicture(store: ItemStore, host: EngineHost, images?: ImageSource): { canvas: HTMLCanvasElement; region: Rect } | null {
  const items: BoardItem[] = store.all()
  const box = union(items.map((item) => store.box(item.id)!))
  if (!box) return null
  const region = { x: box.x - MARGIN, y: box.y - MARGIN, w: box.w + MARGIN * 2, h: box.h + MARGIN * 2 }
  const scale = Math.min(1, MAX_SIDE / Math.max(region.w, region.h))
  const canvas = document.createElement('canvas')
  canvas.width = Math.max(1, Math.round(region.w * scale))
  canvas.height = Math.max(1, Math.round(region.h * scale))
  const ctx = canvas.getContext('2d')!
  ctx.fillStyle = host.color('canvas')
  ctx.fillRect(0, 0, canvas.width, canvas.height)
  ctx.setTransform(scale, 0, 0, scale, -region.x * scale, -region.y * scale)
  const env = { ctx, host, zoom: scale, lod: false, layout: new TextLayoutCache(), measure: canvasMeasure(), images, foreignKeys: foreignKeysOf(items) }
  for (const item of items) drawItem(item, env)
  return { canvas, region }
}

/** A document drawn whole, outside any editor (a template's preview in the gallery). Null when it is empty. */
export function documentPicture(document: BoardDocument, host: EngineHost): HTMLCanvasElement | null {
  registerBuiltins()
  const { items } = parseDocument(document, (type) => !!itemType(type).place)
  const store = new ItemStore(items)
  // Trees written elsewhere (a pack template, an agent) are laid out as the board would open them.
  new PatchItems(treeMoves(store)).apply(store)
  return boardPicture(store, host)?.canvas ?? null
}
