import { registerBuiltins } from './builtins'
import { AddItems, History, PatchItems, RemoveItems, patchOf, type Command } from './commands'
import { bounds, contains, rectFrom, toLocal, union, type Point, type Rect } from './geometry'
import type { EngineHost, EngineState, ToolName } from './host'
import { sidePort, type ConnectorEnd } from './items/connector/routing'
import { linkAt } from './items/drawText'
import { newId, parseDocument, type BoardDocument, type BoardItem, type RichText } from './model'
import { isPlaced, itemType, textKeyOf, type Side } from './registry'
import { ANCHOR_HIT, HANDLE_SIZE, Renderer, type Handle } from './renderer'
import { ItemStore } from './store'
import { MIN_SIZE, resize, rotation } from './tools/transform'
import { Viewport } from './viewport'

type Gesture =
  | { kind: 'pan'; last: Point }
  | { kind: 'move'; start: Point; originals: BoardItem[] }
  | { kind: 'resize'; handle: Exclude<Handle, 'rotate'>; original: BoardItem }
  | { kind: 'rotate'; original: BoardItem }
  | { kind: 'marquee'; start: Point; rect: Rect; additive: boolean; before: string[] }
  | { kind: 'create'; start: Point; rect: Rect }
  /** Drawing a new connector: from where the drag started to the pointer, attached where it is over an item. */
  | { kind: 'connect'; from: ConnectorEnd; to: ConnectorEnd; source: string | null; target: BoardItem | null }
  /** Dragging one end of a selected connector, to attach it elsewhere or let it go. */
  | { kind: 'end'; side: 'from' | 'to'; original: BoardItem; target: BoardItem | null }

/** The item type the connector tool draws. */
const CONNECTOR = 'connector'
const SIDES: Side[] = ['top', 'right', 'bottom', 'left']
/** How far outside its side a hover dot sits, in screen pixels. */
const DOT_OFFSET = 14

const DRAG_THRESHOLD = 3
const NUDGE = 1
const NUDGE_FAR = 10

const CURSORS: Record<Handle, string> = {
  nw: 'nwse-resize', se: 'nwse-resize', ne: 'nesw-resize', sw: 'nesw-resize',
  n: 'ns-resize', s: 'ns-resize', e: 'ew-resize', w: 'ew-resize', rotate: 'grab',
}

/**
 * The whiteboard engine (spec §5): plain TypeScript over two canvases. The page creates it in a container,
 * listens through the host and calls the methods below; it never touches the items itself.
 */
export class Engine {
  private readonly store: ItemStore
  private readonly history: History
  private readonly view = new Viewport()
  private readonly renderer: Renderer
  private readonly extras: Record<string, unknown>
  private selection = new Set<string>()
  private tool: ToolName = 'select'
  private shape = 'basic.rectangle'
  private gesture: Gesture | null = null
  private downAt: Point | null = null
  private hover: BoardItem | null = null
  private spaceDown = false
  private sceneDirty = true
  private frame = 0
  private readonly resizeObserver: ResizeObserver
  private readonly cleanup: (() => void)[] = []

  private readonly container: HTMLElement
  private readonly host: EngineHost

  constructor(container: HTMLElement, host: EngineHost, document: BoardDocument) {
    this.container = container
    this.host = host
    registerBuiltins()
    const { items, ...extras } = parseDocument(document)
    this.extras = extras
    this.store = new ItemStore(items)
    this.history = new History(this.store)
    this.renderer = new Renderer(container, host)

    container.tabIndex = 0
    container.style.outline = 'none'
    container.style.touchAction = 'none'
    const on = <K extends keyof HTMLElementEventMap>(type: K, fn: (e: HTMLElementEventMap[K]) => void, options?: AddEventListenerOptions) => {
      container.addEventListener(type, fn as EventListener, options)
      this.cleanup.push(() => container.removeEventListener(type, fn as EventListener))
    }
    on('pointerdown', (e) => this.onPointerDown(e))
    on('pointermove', (e) => this.onPointerMove(e))
    on('pointerup', (e) => this.onPointerUp(e))
    on('pointercancel', (e) => this.onPointerUp(e))
    on('pointerleave', () => this.setHover(null))
    on('dblclick', (e) => this.onDoubleClick(e))
    on('wheel', (e) => this.onWheel(e), { passive: false })
    on('keydown', (e) => this.onKeyDown(e))
    on('keyup', (e) => {
      if (e.key === ' ') this.spaceDown = false
      this.updateCursor()
    })

    this.resizeObserver = new ResizeObserver(() => this.resize())
    this.resizeObserver.observe(container)
    this.resize()
    this.fit()
  }

  // ── Public API ────────────────────────────────────────────────────────────

  getDocument(): BoardDocument {
    return { ...this.extras, version: 1, items: this.store.all().map(saved) }
  }

  get itemCount(): number {
    return this.store.size
  }

  setTool(tool: ToolName, shape?: string): void {
    this.tool = tool
    if (shape) this.shape = shape
    this.updateCursor()
    this.emitState()
  }

  undo(): void {
    if (this.history.undo()) this.changed(true)
  }

  redo(): void {
    if (this.history.redo()) this.changed(true)
  }

  select(ids: string[]): void {
    this.selection = new Set(ids.filter((id) => this.store.has(id)))
    this.requestRender(false)
    this.emitState()
  }

  /** Deletes the selection and the connectors attached to it (spec Q3), as one undo step. */
  deleteSelection(): void {
    const items = this.selected()
    if (!items.length) return
    const ids = new Set(items.map((item) => item.id))
    const attached = this.store.hangingOn(ids).filter((id) => !ids.has(id)).map((id) => this.store.get(id)!)
    this.selection.clear()
    this.run(new RemoveItems([...items, ...attached]))
  }

  /**
   * Sets a style field on every selected item that offers it: in its `style`, or at the top of the item when the
   * type keeps it there (a connector's `routing`).
   */
  setStyle(key: string, value: string): void {
    const patches = this.selected()
      .filter((item) => itemType(item.type).styles.includes(key as never))
      .map((item) => patchOf(item, key in item ? { [key]: value } : { style: { ...(item.style as object), [key]: value } }))
    if (patches.length) this.run(new PatchItems(patches))
  }

  bringToFront(): void {
    let z = this.store.topZ()
    const items = this.selected().sort((a, b) => a.z - b.z)
    if (items.length) this.run(new PatchItems(items.map((item) => patchOf(item, { z: ++z }))))
  }

  sendToBack(): void {
    let z = this.store.bottomZ()
    const items = this.selected().sort((a, b) => b.z - a.z)
    if (items.length) this.run(new PatchItems(items.map((item) => patchOf(item, { z: --z }))))
  }

  /** The text the editor wrote back; one undo step, nothing when unchanged. */
  setText(id: string, text: RichText): void {
    const item = this.store.get(id)
    if (!item) return
    const key = textKeyOf(item)
    if (JSON.stringify(item[key] ?? []) === JSON.stringify(text)) return
    this.run(new PatchItems([patchOf(item, { [key]: text })]))
  }

  /** Hides an item's text on the canvas while the HTML editor shows it. */
  setEditing(id: string | null): void {
    this.renderer.editing = id
    this.requestRender(true)
  }

  /**
   * Where the HTML text editor goes: the item's unrotated rectangle on screen, the rotation to apply around its
   * center, and the text box inside it in board units (multiply by zoom).
   */
  editorFrame(id: string): { rect: Rect; rotation: number; zoom: number; text: Rect } | null {
    const item = this.store.get(id)
    const text = item && itemType(item.type).textBox(item)
    if (!item || !text) return null
    return { rect: this.view.rectToScreen(item), rotation: item.rotation, zoom: this.view.zoom, text }
  }

  item(id: string): BoardItem | undefined {
    return this.store.get(id)
  }

  zoomTo(zoom: number): void {
    this.view.zoomAt(zoom, { x: this.renderer.width / 2, y: this.renderer.height / 2 })
    this.viewChanged()
  }

  zoomBy(factor: number): void {
    this.zoomTo(this.view.zoom * factor)
  }

  /** Shows every item; an empty board sits at 100% around the origin. */
  fit(): void {
    const all = union(this.store.all().map((item) => this.store.box(item.id)!))
    if (all) this.view.fit(all, this.renderer.width, this.renderer.height)
    else {
      this.view.zoom = 1
      this.view.x = -this.renderer.width / 2
      this.view.y = -this.renderer.height / 2
    }
    this.viewChanged()
  }

  /** Redraws everything, for when the host's colors changed (theme switch). */
  redraw(): void {
    this.requestRender(true)
  }

  focus(): void {
    this.container.focus({ preventScroll: true })
  }

  destroy(): void {
    cancelAnimationFrame(this.frame)
    this.resizeObserver.disconnect()
    this.cleanup.forEach((fn) => fn())
    this.renderer.scene.remove()
    this.renderer.overlay.remove()
  }

  // ── Pointer ───────────────────────────────────────────────────────────────

  private onPointerDown(e: PointerEvent) {
    this.focus()
    if (e.button !== 0 && e.button !== 1) return
    const screen = this.local(e)
    const board = this.view.toBoard(screen)
    this.downAt = screen
    this.container.setPointerCapture(e.pointerId)

    if (e.button === 0 && (e.ctrlKey || e.metaKey)) {
      const href = this.linkAt(board)
      if (href) {
        this.host.openLink(href)
        return
      }
    }
    if (e.button === 1 || this.spaceDown) {
      this.gesture = { kind: 'pan', last: screen }
      this.updateCursor()
      return
    }
    if (this.tool === CONNECTOR) {
      this.startConnect(board, null)
      return
    }
    if (this.tool !== 'select') {
      this.gesture = { kind: 'create', start: board, rect: { ...board, w: 0, h: 0 } }
      return
    }

    const single = this.selected()
    const end = single.length === 1 ? this.endHandleAt(single[0], screen) : null
    if (end) {
      this.gesture = { kind: 'end', side: end, original: single[0], target: null }
      return
    }
    const anchor = this.anchorAt(screen)
    if (anchor) {
      this.startConnect(this.dot(anchor.item, anchor.side), { item: anchor.item.id, anchor: anchor.side })
      return
    }
    const handle = single.length === 1 && !itemType(single[0].type).ends ? this.handleAt(single[0], screen) : null
    if (handle === 'rotate') {
      this.gesture = { kind: 'rotate', original: single[0] }
    } else if (handle) {
      this.gesture = { kind: 'resize', handle, original: single[0] }
    } else {
      const hit = this.itemAt(board)
      if (hit) {
        if (e.shiftKey) {
          if (this.selection.has(hit.id)) this.selection.delete(hit.id)
          else this.selection.add(hit.id)
        } else if (!this.selection.has(hit.id)) {
          this.selection = new Set([hit.id])
        }
        this.emitState()
        const originals = this.selected()
        this.gesture = originals.length ? { kind: 'move', start: board, originals } : null
      } else {
        const before = e.shiftKey ? [...this.selection] : []
        if (!e.shiftKey) this.selection.clear()
        this.gesture = { kind: 'marquee', start: board, rect: { ...board, w: 0, h: 0 }, additive: e.shiftKey, before }
        this.emitState()
      }
    }
    this.requestRender(false)
  }

  private onPointerMove(e: PointerEvent) {
    const screen = this.local(e)
    const board = this.view.toBoard(screen)
    const g = this.gesture
    if (!g) {
      this.setHover(this.tool === 'select' || this.tool === CONNECTOR ? this.itemAt(board) : null)
      const href = this.tool === 'select' ? this.linkAt(board) : null
      this.container.title = href ?? ''
      this.updateCursor(screen, !!href)
      return
    }
    if (g.kind === 'pan') {
      this.view.panBy(screen.x - g.last.x, screen.y - g.last.y)
      g.last = screen
      this.viewChanged()
      return
    }
    const moved = this.downAt && Math.hypot(screen.x - this.downAt.x, screen.y - this.downAt.y) >= DRAG_THRESHOLD
    if (!moved) return

    switch (g.kind) {
      case 'move': {
        const dx = board.x - g.start.x
        const dy = board.y - g.start.y
        g.originals.forEach((o) => this.store.set({ ...o, ...translated(o, dx, dy) }))
        break
      }
      case 'connect': {
        const { end, target } = this.endAt(board, g.source)
        g.to = end
        g.target = target
        break
      }
      case 'end': {
        const other = g.original[g.side === 'from' ? 'to' : 'from'] as ConnectorEnd
        const { end, target } = this.endAt(board, 'item' in other ? other.item : null, g.original.id)
        g.target = target
        this.store.set({ ...g.original, [g.side]: end })
        break
      }
      case 'resize':
        this.store.set({ ...g.original, ...resize(g.original, g.handle, board, e.shiftKey) })
        break
      case 'rotate':
        this.store.set({ ...g.original, rotation: rotation(g.original, board, e.shiftKey) })
        break
      case 'marquee': {
        g.rect = rectFrom(g.start, board)
        const inside = this.store.inRect(g.rect).filter((item) => contains(g.rect, this.store.box(item.id)!)).map((item) => item.id)
        this.selection = new Set([...g.before, ...inside])
        this.emitState()
        break
      }
      case 'create':
        g.rect = rectFrom(g.start, board)
        break
    }
    this.requestRender(false)
    if (g.kind === 'move' || g.kind === 'resize' || g.kind === 'rotate' || g.kind === 'end') this.emitState()
  }

  private onPointerUp(e: PointerEvent) {
    const g = this.gesture
    this.gesture = null
    if (this.container.hasPointerCapture(e.pointerId)) this.container.releasePointerCapture(e.pointerId)
    if (!g) return
    const screen = this.local(e)
    const moved = !!this.downAt && Math.hypot(screen.x - this.downAt.x, screen.y - this.downAt.y) >= DRAG_THRESHOLD

    switch (g.kind) {
      case 'move':
      case 'resize':
      case 'rotate': {
        const originals = g.kind === 'move' ? g.originals : [g.original]
        const patches = originals
          .map((o) => {
            const now = this.store.get(o.id)!
            const fields = g.kind === 'move' ? Object.keys(translated(o, 0, 0)) : ['x', 'y', 'w', 'h', 'rotation']
            return { id: o.id, before: pick(o, fields), after: pick(now, fields) }
          })
          .filter((p) => Object.keys(p.after).length)
        if (moved && patches.length) {
          this.history.record(new PatchItems(patches))
          this.changed(true)
        } else if (g.kind === 'move' && !e.shiftKey) {
          // A click on one item of a selection selects just that one.
          const hit = this.itemAt(this.view.toBoard(screen))
          if (hit) this.select([hit.id])
        }
        break
      }
      case 'create':
        this.create(moved ? g.rect : null, g.start)
        break
      case 'connect':
        if (moved) this.createConnector(g.from, g.to)
        break
      case 'end': {
        const now = this.store.get(g.original.id)!
        if (JSON.stringify(now[g.side]) !== JSON.stringify(g.original[g.side])) {
          this.history.record(new PatchItems([patchOf(g.original, { [g.side]: now[g.side] })]))
          this.changed(true)
        }
        break
      }
      case 'marquee':
        break
    }
    this.updateCursor(screen)
    this.requestRender(true)
    this.emitState()
  }

  private onDoubleClick(e: MouseEvent) {
    if (this.tool !== 'select') return
    const hit = this.itemAt(this.view.toBoard(this.local(e)))
    if (hit && itemType(hit.type).textBox(hit)) this.editText(hit.id)
  }

  private onWheel(e: WheelEvent) {
    e.preventDefault()
    const screen = this.local(e)
    // Pinch on a trackpad arrives as a wheel with ctrl pressed.
    if (e.ctrlKey || e.metaKey) {
      this.view.zoomAt(this.view.zoom * Math.exp(-e.deltaY * 0.01), screen)
    } else if (e.shiftKey && !e.deltaX) {
      this.view.panBy(-e.deltaY, 0)
    } else {
      this.view.panBy(-e.deltaX, -e.deltaY)
    }
    this.viewChanged()
  }

  // ── Keyboard ──────────────────────────────────────────────────────────────

  private onKeyDown(e: KeyboardEvent) {
    const mod = e.ctrlKey || e.metaKey
    const key = e.key
    if (key === ' ') {
      this.spaceDown = true
      this.updateCursor()
      e.preventDefault()
      return
    }
    if (mod && key.toLowerCase() === 'z') {
      if (e.shiftKey) this.redo()
      else this.undo()
    } else if (mod && key.toLowerCase() === 'y') {
      this.redo()
    } else if (mod && key.toLowerCase() === 'a') {
      this.select(this.store.all().map((item) => item.id))
    } else if (key === 'Delete' || key === 'Backspace') {
      this.deleteSelection()
    } else if (key === 'Escape') {
      if (this.tool !== 'select') this.setTool('select')
      else this.select([])
    } else if (key === 'Enter') {
      const [only] = this.selected()
      if (only && itemType(only.type).textBox(only)) this.editText(only.id)
    } else if (key.startsWith('Arrow')) {
      this.nudge(key, e.shiftKey ? NUDGE_FAR : NUDGE)
    } else if (!mod && (key === '+' || key === '=')) {
      this.zoomBy(1.25)
    } else if (!mod && key === '-') {
      this.zoomBy(0.8)
    } else if (!mod && key === '0') {
      this.zoomTo(1)
    } else if (!mod && key === '1') {
      this.fit()
    } else {
      return
    }
    e.preventDefault()
  }

  private nudge(key: string, step: number) {
    const dx = key === 'ArrowLeft' ? -step : key === 'ArrowRight' ? step : 0
    const dy = key === 'ArrowUp' ? -step : key === 'ArrowDown' ? step : 0
    const items = this.selected()
    const patches = items.map((item) => patchOf(item, translated(item, dx, dy))).filter((p) => Object.keys(p.after).length)
    if (patches.length) this.run(new PatchItems(patches))
  }

  // ── Helpers ───────────────────────────────────────────────────────────────

  private create(rect: Rect | null, at: Point) {
    const definition = itemType(this.tool)
    const size = rect && rect.w >= MIN_SIZE && rect.h >= MIN_SIZE ? rect : null
    const w = size?.w ?? definition.defaultSize.w
    const h = size?.h ?? definition.defaultSize.h
    const item: BoardItem = {
      id: newId(),
      type: this.tool,
      x: size?.x ?? at.x - w / 2,
      y: size?.y ?? at.y - h / 2,
      w,
      h,
      rotation: 0,
      z: this.store.topZ() + 1,
      ...definition.create({ shape: this.shape }),
    }
    const createdTool = this.tool
    this.run(new AddItems([item]))
    this.tool = 'select'
    this.select([item.id])
    if (createdTool === 'sticky') this.editText(item.id)
  }

  private startConnect(at: Point, from: ConnectorEnd | null) {
    const start = from ? null : this.endAt(at, null)
    const end = from ?? start!.end
    this.gesture = { kind: 'connect', from: end, to: { x: at.x, y: at.y }, source: 'item' in end ? end.item : null, target: null }
    this.setHover(null)
  }

  /** A connector from the gesture, as the store would place it, to draw while it is being dragged out. */
  private draftConnector(from: ConnectorEnd, to: ConnectorEnd): BoardItem {
    const definition = itemType(CONNECTOR)
    const item = { id: '', type: CONNECTOR, x: 0, y: 0, w: 1, h: 1, rotation: 0, z: this.store.topZ() + 1, ...definition.create({}), from, to }
    return definition.place!(item, (id) => this.store.get(id))
  }

  private createConnector(from: ConnectorEnd, to: ConnectorEnd) {
    // Both ends on one item draws nothing useful.
    if ('item' in from && 'item' in to && from.item === to.item) return
    const item = { ...this.draftConnector(from, to), id: newId() }
    this.run(new AddItems([item]))
    this.tool = 'select'
    this.select([item.id])
  }

  /** What an end becomes at a board point: attached to the item under it (at the side under the pointer, else auto), or free. */
  private endAt(p: Point, exclude: string | null, self?: string): { end: ConnectorEnd; target: BoardItem | null } {
    const hit = this.itemAt(p, (item) => !!itemType(item.type).connectable && item.id !== exclude && item.id !== self)
    if (!hit) return { end: { x: p.x, y: p.y }, target: null }
    const screen = this.view.toScreen(p)
    const side = SIDES.find((s) => {
      const at = this.view.toScreen(sidePort(hit, s).point)
      return Math.hypot(at.x - screen.x, at.y - screen.y) <= ANCHOR_HIT * 1.5
    })
    return { end: { item: hit.id, anchor: side ?? 'auto' }, target: hit }
  }

  /** The item whose connection dots show: the one under the pointer (connector tool, or the select tool's hover). */
  private anchorItem(): BoardItem | null {
    const g = this.gesture
    if (g?.kind === 'connect' || g?.kind === 'end') return g.target
    if (g || !this.hover || !itemType(this.hover.type).connectable) return null
    return this.tool === 'select' || this.tool === CONNECTOR ? this.hover : null
  }

  /** The connection dot under a screen point, on the item showing them. */
  private anchorAt(screen: Point): { item: BoardItem; side: Side } | null {
    const item = this.anchorItem()
    if (!item) return null
    for (const side of SIDES) {
      const at = this.view.toScreen(this.dot(item, side))
      if (Math.hypot(at.x - screen.x, at.y - screen.y) <= ANCHOR_HIT) return { item, side }
    }
    return null
  }

  /** Where a connection dot shows on hover: just outside the side, so grabbing the edge still moves the item. */
  private dot(item: BoardItem, side: Side): Point {
    const { point, dir } = sidePort(item, side)
    const away = DOT_OFFSET / this.view.zoom
    return { x: point.x + dir!.x * away, y: point.y + dir!.y * away }
  }

  /** The end handle of a selected connector under a screen point. */
  private endHandleAt(item: BoardItem, screen: Point): 'from' | 'to' | null {
    const ends = itemType(item.type).ends?.(item)
    if (!ends) return null
    const near = (p: Point) => {
      const s = this.view.toScreen(p)
      return Math.hypot(s.x - screen.x, s.y - screen.y) <= HANDLE_SIZE
    }
    return near(ends[0]) ? 'from' : near(ends[1]) ? 'to' : null
  }

  private editText(id: string) {
    const item = this.store.get(id)
    if (!item) return
    this.select([id])
    this.host.onEditText(item)
  }

  private run(command: Command) {
    this.history.run(command)
    this.changed(true)
  }

  /** After a command, undo or redo: drop ids that left the board, redraw, tell the host. */
  private changed(scene: boolean) {
    for (const id of this.selection) if (!this.store.has(id)) this.selection.delete(id)
    this.requestRender(scene)
    this.emitState()
    this.host.onChange(this.getDocument())
  }

  private viewChanged() {
    this.requestRender(true)
    this.emitState()
  }

  private selected(): BoardItem[] {
    return [...this.selection].map((id) => this.store.get(id)).filter((item): item is BoardItem => !!item)
  }

  /** The topmost item under a board point, with a few screen pixels of tolerance. */
  private itemAt(p: Point, accept?: (item: BoardItem) => boolean): BoardItem | null {
    const tolerance = 4 / this.view.zoom
    const near = this.store.inRect({ x: p.x - tolerance, y: p.y - tolerance, w: tolerance * 2, h: tolerance * 2 })
    for (let i = near.length - 1; i >= 0; i--) {
      const item = near[i]
      if (accept && !accept(item)) continue
      if (itemType(item.type).hitTest(item, toLocal(item, p), tolerance)) return item
    }
    return null
  }

  /** The safe link (http, https, mailto) under a board point, in the topmost item's text. */
  private linkAt(p: Point): string | null {
    const item = this.itemAt(p)
    const box = item && itemType(item.type).textBox(item)
    if (!item || !box || item.id === this.renderer.editing) return null
    const href = linkAt(item, box, toLocal(item, p), this.renderer.layout, this.renderer.measure, this.host.fontFamily)
    return href && /^(https?:|mailto:)/i.test(href) ? href : null
  }

  private handleAt(item: BoardItem, screen: Point): Handle | null {
    const points = this.renderer.handlePoints(this.view, item)
    for (const [name, p] of Object.entries(points) as [Handle, Point][]) {
      if (Math.abs(p.x - screen.x) <= HANDLE_SIZE && Math.abs(p.y - screen.y) <= HANDLE_SIZE) return name
    }
    return null
  }

  private setHover(item: BoardItem | null) {
    if (item?.id === this.hover?.id) return
    this.hover = item
    this.requestRender(false)
  }

  private updateCursor(screen?: Point, overLink = false) {
    let cursor = 'default'
    if (this.gesture?.kind === 'pan') cursor = 'grabbing'
    else if (this.spaceDown) cursor = 'grab'
    else if (this.tool !== 'select') cursor = 'crosshair'
    else if (screen) {
      const [only] = this.selection.size === 1 ? this.selected() : []
      const handle = only && !itemType(only.type).ends ? this.handleAt(only, screen) : null
      if (handle) cursor = CURSORS[handle]
      else if (this.anchorAt(screen) || (only && this.endHandleAt(only, screen))) cursor = 'crosshair'
      else if (overLink) cursor = 'pointer'
      else if (this.hover) cursor = 'move'
    }
    this.container.style.cursor = cursor
  }

  private local(e: MouseEvent): Point {
    const r = this.container.getBoundingClientRect()
    return { x: e.clientX - r.left, y: e.clientY - r.top }
  }

  private resize() {
    const r = this.container.getBoundingClientRect()
    this.renderer.resize(Math.max(1, r.width), Math.max(1, r.height), window.devicePixelRatio || 1)
    this.requestRender(true)
  }

  private requestRender(scene: boolean) {
    if (scene) this.sceneDirty = true
    if (this.frame) return
    this.frame = requestAnimationFrame(() => {
      this.frame = 0
      this.render()
    })
  }

  private render() {
    const g = this.gesture
    const moved = !!g && (g.kind === 'move' || g.kind === 'resize' || g.kind === 'rotate' || g.kind === 'end')
    const ids = !moved ? [] : g.kind === 'move' ? g.originals.map((o) => o.id) : [g.original.id]
    // What hangs on the dragged items moves with them, on the top layer too.
    const live = [...ids, ...this.store.hangingOn(ids).filter((id) => !ids.includes(id))].map((id) => this.store.get(id)!).filter(Boolean)
    if (this.sceneDirty || moved) {
      // While dragging, the scene leaves the dragged items out once and the top layer draws them every frame.
      const hidden = new Set(live.map((item) => item.id))
      if (this.sceneDirty || this.hiddenKey !== [...hidden].join()) {
        this.renderer.drawScene(this.store, this.view, hidden)
        this.hiddenKey = [...hidden].join()
      }
      this.sceneDirty = false
    }
    const selected = this.selected()
    const creating = g?.kind === 'create' ? g.rect : null
    const anchors = this.anchorItem()
    this.renderer.drawOverlay(this.view, {
      live: g?.kind === 'connect' ? [...live, this.draftConnector(g.from, g.to)] : live,
      // While a connector is dragged, the dots sit where it would attach; on hover, just outside.
      anchors: !anchors ? [] : SIDES.map((side) => (g ? sidePort(anchors, side).point : this.dot(anchors, side))),
      target: g?.kind === 'connect' || g?.kind === 'end' ? g.target : null,
      selected,
      handles: !g && selected.length === 1,
      hover: g ? null : this.hover,
      marquee: g?.kind === 'marquee' ? g.rect : creating,
    })
  }

  private hiddenKey = ''

  private emitState() {
    const boxes = this.selected().map((item) => bounds(item))
    const box = union(boxes)
    const state: EngineState = {
      tool: this.tool,
      shape: this.shape,
      selection: [...this.selection],
      selectionRect: box ? this.view.rectToScreen(box) : null,
      zoom: this.view.zoom,
      canUndo: this.history.canUndo,
      canRedo: this.history.canRedo,
      busy: !!this.gesture && this.gesture.kind !== 'pan',
    }
    this.host.onStateChange(state)
  }
}

/** The fields that move an item by (dx, dy): its type's own (a connector moves its free ends), else x and y. */
function translated(item: BoardItem, dx: number, dy: number): Partial<BoardItem> {
  const definition = itemType(item.type)
  return definition.translate ? definition.translate(item, dx, dy) : { x: item.x + dx, y: item.y + dy }
}

function pick(item: BoardItem, fields: string[]): Partial<BoardItem> {
  const out: Partial<BoardItem> = {}
  for (const field of fields) out[field] = item[field]
  return out
}

/** An item as saved: a placed item (a connector) without the box the store computed for it (spec Q3, D1). */
function saved(item: BoardItem): BoardItem {
  if (!isPlaced(item.type)) return item
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  const { x, y, w, h, rotation, ...rest } = item
  return rest as BoardItem
}
