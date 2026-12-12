import { corners, type Point, type Rect } from './geometry'
import type { EngineHost } from './host'
import type { BoardItem } from './model'
import { itemType, textKeyOf, type DrawEnv, type ImageSource } from './registry'
import type { ItemStore } from './store'
import { TextLayoutCache, type Measure } from './textLayout'
import { HANDLE_SPOTS, type Handle } from './transform'
import type { Viewport } from './viewport'
import { branchLine, foldSpot, layoutOf, rootOf } from './tree'
import { foreignKeysOf } from './items/dbtable'

/** Under this zoom, items draw cheap (level of detail). */
export const LOD_ZOOM = 0.3
export const HANDLE_SIZE = 8
export const ROTATE_OFFSET = 24
/** Snapping guides: one strong red, readable on both themes and any background. */
const GUIDE_COLOR = '#f5222d'

export interface OverlayState {
  /** Items drawn on the top layer (being dragged), left out of the scene meanwhile. */
  live: BoardItem[]
  selected: BoardItem[]
  /** Draw handles: one item selected and nothing in progress. */
  handles: boolean
  hover: BoardItem | null
  /** A rectangle being drawn (marquee or a new item), in board units. */
  marquee: Rect | null
  /** The item being resized: its width and height show beside it. */
  sizing: BoardItem | null
  /** A connector being drawn: from where it starts to the pointer, in board units. */
  drawing: Point[] | null
  /** The find match shown, outlined thicker. */
  found: BoardItem | null
  /** Snapping guides, in board units. */
  guides: { x1: number; y1: number; x2: number; y2: number }[]
  /** The quick-add dots of the selected item, on screen. */
  dots: Point[]
  /** The centers of the link marks of the linked items in view, on screen. */
  links: Point[]
}

/** Draws an item in its place: the context is moved and turned into the item's frame first. */
export function drawItem(item: BoardItem, env: DrawEnv): void {
  const { ctx } = env
  ctx.save()
  ctx.translate(item.x + item.w / 2, item.y + item.h / 2)
  if (item.rotation) ctx.rotate((item.rotation * Math.PI) / 180)
  ctx.translate(-item.w / 2, -item.h / 2)
  itemType(item.type).draw(item, env)
  ctx.restore()
}

/** A canvas measure that sets the font only when it changes (setting it is the slow part). */
export function canvasMeasure(): Measure {
  const ctx = document.createElement('canvas').getContext('2d')!
  let current = ''
  return (text, font) => {
    if (current !== font) ctx.font = current = font
    return ctx.measureText(text).width
  }
}

/**
 * Two stacked canvases: the scene, redrawn only when it changes, and the interaction layer on top (selection,
 * handles, marquee, the items being dragged), redrawn on every pointer move.
 */
export class Renderer {
  readonly scene: HTMLCanvasElement
  readonly overlay: HTMLCanvasElement
  readonly layout = new TextLayoutCache()
  readonly measure = canvasMeasure()
  width = 0
  height = 0
  /** The item the HTML editor shows meanwhile; drawn without its text. */
  editing: string | null = null
  /** The text part being edited, when not the main text (a grid's cell). */
  editingSlot: string | null = null
  /** The board's decoded images, when the host loads them. */
  images: (ImageSource & { clear(): void }) | null = null
  /** The tables' foreign key columns as of the last scene drawn; live (dragged) tables use them too. */
  private foreignKeys = new Map<string, Set<string>>()
  private dpr = 1
  private sceneCtx: CanvasRenderingContext2D
  private overlayCtx: CanvasRenderingContext2D
  private readonly host: EngineHost

  constructor(container: HTMLElement, host: EngineHost) {
    this.host = host
    this.scene = layer(container)
    this.overlay = layer(container)
    this.sceneCtx = this.scene.getContext('2d')!
    this.overlayCtx = this.overlay.getContext('2d')!
  }

  resize(width: number, height: number, dpr: number): void {
    this.width = width
    this.height = height
    this.dpr = dpr
    for (const canvas of [this.scene, this.overlay]) {
      canvas.width = Math.round(width * dpr)
      canvas.height = Math.round(height * dpr)
      canvas.style.width = `${width}px`
      canvas.style.height = `${height}px`
    }
  }

  /** The board: its background (`board.background`, `none` for no dots) and items; `board.lineJumps` hops lines. */
  drawScene(store: ItemStore, view: Viewport, hidden: Set<string>, board?: Record<string, unknown>): void {
    const ctx = this.sceneCtx
    const background = typeof board?.background === 'string' ? board.background : null
    ctx.setTransform(1, 0, 0, 1, 0, 0)
    ctx.fillStyle = this.host.color(background && background !== 'none' ? background : 'canvas')
    ctx.fillRect(0, 0, this.scene.width, this.scene.height)
    if (background !== 'none') this.drawGrid(ctx, view)
    this.toBoard(ctx, view)
    // ponytail: every reference is read on each scene draw; index them in the store if boards grow to thousands.
    this.foreignKeys = foreignKeysOf(store.all())
    const env = this.env(ctx, view)
    const visible = store.inRect(view.visible(this.width, this.height))
    if (board?.lineJumps === true) {
      const lines = visible.filter((item) => item.type === 'connector')
      env.under = (item) => lines.filter((other) => other.z < item.z)
    }
    for (const item of visible) {
      if (hidden.has(item.id) || store.isHidden(item.id) || itemType(item.type).attachedTo?.(item).some((id) => store.isHidden(id))) continue
      // ponytail: a branch line is drawn with its child, so it is missing while only the parent is in view.
      const parent = item.tree?.parent ? store.get(item.tree.parent) : undefined
      if (parent) drawItem(branchLine(parent, item, layoutOf(rootOf(parent, (id) => store.get(id)))), env)
      this.drawItem(item, env)
      if (item.tree?.collapsed) this.drawFold(item, store, env)
    }
  }

  /** A collapsed node's badge: how many nodes it hides, on its side away from the root. */
  private drawFold(item: BoardItem, store: ItemStore, env: DrawEnv) {
    const hidden = store.branch(item.id).length
    if (!hidden) return
    const { ctx, zoom } = env
    const spot = foldSpot(item, rootOf(item, (id) => store.get(id)))
    const r = 10 / zoom
    const x = spot.point.x + (spot.dir?.x ?? 0) * r * 1.4
    const y = spot.point.y + (spot.dir?.y ?? 0) * r * 1.4
    ctx.beginPath()
    ctx.arc(x, y, r, 0, Math.PI * 2)
    ctx.fillStyle = this.host.color('canvas')
    ctx.fill()
    ctx.strokeStyle = this.host.color('gray')
    ctx.lineWidth = 1.5 / zoom
    ctx.stroke()
    ctx.fillStyle = this.host.color('black')
    ctx.font = `600 ${10 / zoom}px ${this.host.fontFamily}`
    ctx.textAlign = 'center'
    ctx.textBaseline = 'middle'
    ctx.fillText(String(hidden), x, y)
  }

  drawOverlay(view: Viewport, state: OverlayState): void {
    const ctx = this.overlayCtx
    ctx.setTransform(1, 0, 0, 1, 0, 0)
    ctx.clearRect(0, 0, this.overlay.width, this.overlay.height)
    if (state.live.length) {
      this.toBoard(ctx, view)
      const env = this.env(ctx, view)
      state.live.forEach((item) => this.drawItem(item, env))
    }

    ctx.setTransform(this.dpr, 0, 0, this.dpr, 0, 0)
    const accent = this.host.color('selection')
    ctx.strokeStyle = accent
    if (state.hover && !state.selected.some((s) => s.id === state.hover!.id)) {
      ctx.lineWidth = 1
      this.outline(ctx, view, state.hover)
    }
    if (state.found) {
      ctx.lineWidth = 3
      this.outline(ctx, view, state.found)
    }
    ctx.lineWidth = 1.5
    state.selected.forEach((item) => this.outline(ctx, view, item))
    if (state.handles && state.selected.length === 1) this.drawHandles(ctx, view, state.selected[0])
    for (const item of state.selected) if (item.locked) this.drawLock(ctx, view, item)
    if (state.sizing) this.drawSize(ctx, view, state.sizing)
    for (const p of state.links) this.drawLinkMark(ctx, p)
    if (state.dots.length) {
      ctx.save()
      ctx.fillStyle = accent
      ctx.globalAlpha = 0.85
      for (const p of state.dots) {
        ctx.beginPath()
        ctx.arc(p.x, p.y, 5, 0, Math.PI * 2)
        ctx.fill()
      }
      ctx.restore()
    }
    if (state.guides.length) {
      ctx.save()
      ctx.lineWidth = 1
      ctx.strokeStyle = GUIDE_COLOR
      for (const g of state.guides) this.polyline(ctx, [view.toScreen({ x: g.x1, y: g.y1 }), view.toScreen({ x: g.x2, y: g.y2 })])
      ctx.restore()
    }
    if (state.drawing) {
      ctx.lineWidth = 2
      ctx.setLineDash([6, 4])
      this.polyline(ctx, state.drawing.map((p) => view.toScreen(p)))
      ctx.setLineDash([])
    }
    if (state.marquee) {
      const r = view.rectToScreen(state.marquee)
      ctx.globalAlpha = 0.08
      ctx.fillStyle = accent
      ctx.fillRect(r.x, r.y, r.w, r.h)
      ctx.globalAlpha = 1
      ctx.lineWidth = 1
      ctx.strokeRect(r.x + 0.5, r.y + 0.5, r.w, r.h)
    }
  }

  /** Where each handle of an item is on screen: a box's eight and the turn, or a line's two ends. */
  handlePoints(view: Viewport, item: BoardItem): Partial<Record<Handle | 'from' | 'to', Point>> {
    const line = itemType(item.type).line?.(item)
    if (line) return line.length ? { from: view.toScreen(line[0]), to: view.toScreen(line[line.length - 1]) } : {}
    const type = itemType(item.type)
    if (type.container === 'group') return {}
    const pts = corners(item).map((p) => view.toScreen(p))
    const lerp = (a: Point, b: Point, t: number) => ({ x: a.x + (b.x - a.x) * t, y: a.y + (b.y - a.y) * t })
    const spot = ([fx, fy]: [number, number]) => lerp(lerp(pts[0], pts[1], fx), lerp(pts[3], pts[2], fx), fy)
    const top = spot([0.5, 0])
    const bottom = spot([0.5, 1])
    const len = Math.hypot(top.x - bottom.x, top.y - bottom.y) || 1
    const result = {} as Record<Handle, Point>
    for (const [name, at] of Object.entries(HANDLE_SPOTS)) result[name as Handle] = spot(at)
    if (!type.fixedRotation) result.rotate = { x: top.x + ((top.x - bottom.x) / len) * ROTATE_OFFSET, y: top.y + ((top.y - bottom.y) / len) * ROTATE_OFFSET }
    return result
  }

  private drawHandles(ctx: CanvasRenderingContext2D, view: Viewport, item: BoardItem) {
    ctx.fillStyle = this.host.color('canvas')
    ctx.lineWidth = 1.5
    for (const [name, p] of Object.entries(this.handlePoints(view, item))) {
      ctx.beginPath()
      if (name === 'rotate' || name === 'from' || name === 'to') ctx.arc(p.x, p.y, HANDLE_SIZE / 2 + 1, 0, Math.PI * 2)
      else ctx.rect(p.x - HANDLE_SIZE / 2, p.y - HANDLE_SIZE / 2, HANDLE_SIZE, HANDLE_SIZE)
      ctx.fill()
      ctx.stroke()
    }
  }

  /** A link mark: an arrow pointing out, on the selection color, 16 px square. */
  private drawLinkMark(ctx: CanvasRenderingContext2D, p: Point) {
    ctx.save()
    ctx.fillStyle = this.host.color('selection')
    ctx.beginPath()
    ctx.roundRect(p.x - 8, p.y - 8, 16, 16, 4)
    ctx.fill()
    ctx.strokeStyle = '#ffffff'
    ctx.lineWidth = 1.5
    ctx.lineCap = 'round'
    ctx.beginPath()
    ctx.moveTo(p.x - 3.5, p.y + 3.5)
    ctx.lineTo(p.x + 3.5, p.y - 3.5)
    ctx.moveTo(p.x - 1, p.y - 3.5)
    ctx.lineTo(p.x + 3.5, p.y - 3.5)
    ctx.lineTo(p.x + 3.5, p.y + 1)
    ctx.stroke()
    ctx.restore()
  }

  /** A small padlock at a locked item's top-right corner. */
  private drawLock(ctx: CanvasRenderingContext2D, view: Viewport, item: BoardItem) {
    const corner = view.toScreen(corners(item)[1])
    const x = corner.x + 6
    const y = corner.y - 16
    ctx.save()
    ctx.fillStyle = this.host.color('selection')
    ctx.lineWidth = 1.5
    ctx.beginPath()
    ctx.arc(x + 5, y + 6, 3.2, Math.PI, 0)
    ctx.stroke()
    ctx.fillRect(x, y + 6, 10, 8)
    ctx.restore()
  }

  /** `w × h` in board units under the item being resized. */
  private drawSize(ctx: CanvasRenderingContext2D, view: Viewport, item: BoardItem) {
    const box = view.rectToScreen(item)
    const text = `${Math.round(item.w)} × ${Math.round(item.h)}`
    ctx.save()
    ctx.font = `12px ${this.host.fontFamily}`
    const w = ctx.measureText(text).width + 12
    const x = box.x + box.w / 2 - w / 2
    const y = box.y + box.h + 10
    ctx.fillStyle = this.host.color('selection')
    ctx.beginPath()
    ctx.roundRect(x, y, w, 20, 4)
    ctx.fill()
    ctx.fillStyle = '#ffffff'
    ctx.textBaseline = 'middle'
    ctx.fillText(text, x + 6, y + 10)
    ctx.restore()
  }

  /** The item's box on screen, or its line. */
  private outline(ctx: CanvasRenderingContext2D, view: Viewport, item: BoardItem) {
    const line = itemType(item.type).line?.(item)
    if (line) return this.polyline(ctx, line.map((p) => view.toScreen(p)))
    this.polyline(ctx, [...corners(item), corners(item)[0]].map((p) => view.toScreen(p)))
  }

  private polyline(ctx: CanvasRenderingContext2D, points: Point[]) {
    ctx.beginPath()
    points.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)))
    ctx.stroke()
  }

  private drawItem(item: BoardItem, env: DrawEnv) {
    drawItem(item.id === this.editing ? { ...item, data: this.editingSlot ? itemType(item.type).withSlotText!(item, this.editingSlot, []) : { ...item.data, [textKeyOf(item)]: [] } } : item, env)
  }

  /** Dots every few board units, spaced so they stay at least 20 px apart, fading as they get dense. */
  private drawGrid(ctx: CanvasRenderingContext2D, view: Viewport) {
    let step = 40
    while (step * view.zoom < 20) step *= 2
    const visible = view.visible(this.width, this.height)
    const size = Math.max(1, 1.5 * this.dpr)
    ctx.fillStyle = this.host.color('grid')
    ctx.globalAlpha = Math.min(1, (step * view.zoom) / 40)
    for (let x = Math.ceil(visible.x / step) * step; x < visible.x + visible.w; x += step) {
      for (let y = Math.ceil(visible.y / step) * step; y < visible.y + visible.h; y += step) {
        ctx.fillRect((x - view.x) * view.zoom * this.dpr - size / 2, (y - view.y) * view.zoom * this.dpr - size / 2, size, size)
      }
    }
    ctx.globalAlpha = 1
  }

  private toBoard(ctx: CanvasRenderingContext2D, view: Viewport) {
    const s = view.zoom * this.dpr
    ctx.setTransform(s, 0, 0, s, -view.x * s, -view.y * s)
  }

  private env(ctx: CanvasRenderingContext2D, view: Viewport): DrawEnv {
    return { ctx, host: this.host, zoom: view.zoom, lod: view.zoom < LOD_ZOOM, layout: this.layout, measure: this.measure, images: this.images ?? undefined, foreignKeys: this.foreignKeys }
  }
}

function layer(container: HTMLElement): HTMLCanvasElement {
  const canvas = document.createElement('canvas')
  canvas.style.position = 'absolute'
  canvas.style.inset = '0'
  canvas.style.display = 'block'
  container.appendChild(canvas)
  return canvas
}
