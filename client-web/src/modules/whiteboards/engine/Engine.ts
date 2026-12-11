import { registerBuiltins } from './builtins'
import { AddItems, History, PatchItems, RemoveItems, patchOf, type Command, type ItemPatch } from './commands'
import { bounds, contains, rectFrom, toLocal, union, type Point, type Rect } from './geometry'
import type { EngineHost, EngineState, ToolName } from './host'
import { textLayout } from './items/drawText'
import { textHeight } from './items/text'
import type { ConnectorEnd } from './items/connector/routing'
import { isLocked, newId, parseDocument, type BoardDocument, type BoardItem, type ItemData, type RawItem } from './model'
import { boardPicture } from './picture'
import { itemType, shapeOf, textItem, type ToolOptions } from './registry'
import { HANDLE_SIZE, Renderer } from './renderer'
import { ItemStore, byZ } from './store'
import type { RichText } from './text'
import { alignOf, familyOf, valignOf, type Align, type VAlign } from './textLayout'
import { MIN_SIZE, resize, rotation, type Handle } from './transform'
import { Viewport } from './viewport'

type Gesture =
  | { kind: 'pan'; last: Point }
  /** Moving the selection: what moves, as it was when the drag started. */
  | { kind: 'move'; start: Point; originals: BoardItem[] }
  | { kind: 'resize'; handle: Exclude<Handle, 'rotate'>; original: BoardItem }
  | { kind: 'rotate'; original: BoardItem }
  | { kind: 'marquee'; start: Point; rect: Rect; before: string[] }
  | { kind: 'create'; start: Point; rect: Rect }
  /** Drawing a connector from `from` (an item or a point) to the pointer. */
  | { kind: 'connect'; from: ConnectorEnd; start: Point; end: Point }
  /** Dragging one end of a connector onto an item or a free spot. */
  | { kind: 'end'; key: 'from' | 'to'; original: BoardItem }

type HandleName = Handle | 'from' | 'to'

/** Where the HTML text editor goes over an item (see {@link Engine.editorFrame}). */
export interface EditorFrame {
  /** The item's unrotated rectangle on screen, turned by `rotation` around its center. */
  rect: Rect
  rotation: number
  zoom: number
  /** The text box inside the item, in board units (multiply by zoom). */
  text: Rect
  valign: VAlign
  align: Align
  /** The size the text is drawn at (an `auto` size as it fits now) and its family. */
  size: number
  family: string
  /** The box grows with the text (free text). */
  grow: boolean
}

const DRAG_THRESHOLD = 3
const NUDGE = 1
const NUDGE_FAR = 10
const TOOL_KEYS: Record<string, [ToolName, string?]> = {
  v: ['select'], n: ['sticky'], t: ['text'], c: ['connector'], r: ['shape', 'basic.rectangle'], o: ['shape', 'basic.ellipse'], d: ['shape', 'basic.diamond'],
}
const CURSORS: Record<HandleName, string> = {
  nw: 'nwse-resize', se: 'nwse-resize', ne: 'nesw-resize', sw: 'nesw-resize',
  n: 'ns-resize', s: 'ns-resize', e: 'ew-resize', w: 'ew-resize', rotate: 'grab', from: 'crosshair', to: 'crosshair',
}

/**
 * The whiteboard engine: plain TypeScript over two canvases. The page creates it in a container, listens through the
 * host and calls the methods below; it never touches the items itself.
 */
export class Engine {
  private readonly store: ItemStore
  private readonly history: History
  private readonly view = new Viewport()
  private readonly renderer: Renderer
  /** The board's settings and the items the engine does not draw yet (groups), saved back as they came. */
  private readonly board: Record<string, unknown> | undefined
  // ponytail: groups ride along untouched; deleting all a group holds leaves it empty until groups are drawn (piece 6).
  private readonly kept: RawItem[]
  private selection = new Set<string>()
  private tool: ToolName = 'select'
  /** What the tool places: the shape and its catalog size and colors. */
  private options: ToolOptions = { shape: 'basic.rectangle' }
  private gesture: Gesture | null = null
  private downAt: Point | null = null
  private hover: BoardItem | null = null
  private spaceDown = false
  private sceneDirty = true
  private hiddenKey = ''
  private frame = 0
  private readonly resizeObserver: ResizeObserver
  private readonly cleanup: (() => void)[] = []
  private readonly container: HTMLElement
  private readonly host: EngineHost

  constructor(container: HTMLElement, host: EngineHost, document: BoardDocument) {
    this.container = container
    this.host = host
    registerBuiltins()
    const { board, items, kept } = parseDocument(document, (type) => !!itemType(type).place)
    this.board = board
    this.kept = kept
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
    const placed = this.store.all().map((item) => {
      if (!itemType(item.type).place) return item as unknown as RawItem
      // A placed item's box is the engine's, never the document's.
      const raw: RawItem = { ...item }
      for (const key of ['x', 'y', 'w', 'h', 'rotation']) delete raw[key]
      return raw
    })
    const items = [...this.kept, ...placed].sort((a, b) => Number(a.z) - Number(b.z))
    return { version: 1, ...(this.board ? { board: this.board } : {}), items }
  }

  /** The board drawn whole (its picture), with the host given (the light theme, whoever takes it). */
  picture(host: EngineHost) {
    return boardPicture(this.store, host)
  }

  /** Picks a tool; `options` say what the shape tool places (the shape, its size and colors from its pack). */
  setTool(tool: ToolName, options?: ToolOptions): void {
    this.tool = tool
    if (options) this.options = options
    this.updateCursor()
    this.emitState()
  }

  undo(): void {
    if (this.history.undo()) this.changed()
  }

  redo(): void {
    if (this.history.redo()) this.changed()
  }

  select(ids: string[]): void {
    this.selection = new Set(ids.filter((id) => this.store.has(id)))
    this.requestRender(false)
    this.emitState()
  }

  deleteSelection(): void {
    const items = this.selected().filter((item) => !isLocked(item))
    if (!items.length) return
    // Connectors attached to what goes, go too (as in the API).
    const ids = new Set(items.map((item) => item.id))
    const gone = [...items, ...this.store.attachedTo(ids).filter((item) => !ids.has(item.id))]
    gone.forEach((item) => this.selection.delete(item.id))
    this.run(new RemoveItems(gone))
  }

  /** Sets an item's text; a free text left empty goes away, as in other boards. */
  setText(id: string, text: RichText): void {
    const item = this.store.get(id)
    if (!item || isLocked(item)) return
    const type = itemType(item.type)
    if (type.autoHeight && !text.length) return this.run(new RemoveItems([item]))
    const key = type.textKey ?? 'text'
    if (JSON.stringify(item.data[key] ?? []) === JSON.stringify(text)) return
    const data: ItemData = { ...item.data, [key]: text.length || key === 'text' ? text : undefined }
    if (data[key] === undefined) delete data[key]
    this.run(new PatchItems(this.fitHeights([patchOf(item, { data })])))
  }

  /** Sets one style field of an item (the text editor's alignment buttons). */
  setStyle(id: string, key: string, value: string): void {
    const item = this.store.get(id)
    if (!item || isLocked(item) || item.data.style?.[key] === value) return
    this.run(new PatchItems([patchOf(item, { data: { ...item.data, style: { ...item.data.style, [key]: value } } })]))
  }

  /** Hides an item's text on the canvas while the HTML editor shows it. */
  setEditing(id: string | null): void {
    this.renderer.editing = id
    this.requestRender(true)
  }

  /** Where the HTML text editor goes over an item, or null when it holds no text. */
  editorFrame(id: string): EditorFrame | null {
    const item = this.store.get(id)
    const text = item && itemType(item.type).textBox(item)
    if (!item || !text) return null
    const grow = !!itemType(item.type).autoHeight
    const style = textItem(item).data.style
    const { size } = textLayout(textItem(item), text, this.renderer.layout, this.renderer.measure, this.host.fontFamily)
    return {
      rect: this.view.rectToScreen(item), rotation: item.rotation, zoom: this.view.zoom, text, grow, size,
      valign: grow ? 'top' : valignOf(style), align: alignOf(style), family: familyOf(style, this.host.fontFamily),
    }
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

  /** Draws everything again: the theme or a font changed. */
  redraw(): void {
    this.renderer.layout.clear()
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

    if (e.button === 1 || this.spaceDown) {
      this.gesture = { kind: 'pan', last: screen }
      this.updateCursor()
      return
    }
    if (this.tool === 'connector') {
      const target = this.targetAt(board)
      this.gesture = { kind: 'connect', from: target ? { item: target.id, anchor: 'auto' } : board, start: board, end: board }
      return
    }
    if (this.tool !== 'select') {
      this.gesture = { kind: 'create', start: board, rect: { ...board, w: 0, h: 0 } }
      return
    }

    const [only, ...rest] = this.selected()
    const handle = only && !rest.length && !isLocked(only) ? this.handleAt(only, screen) : null
    if (handle === 'from' || handle === 'to') this.gesture = { kind: 'end', key: handle, original: only }
    else if (handle === 'rotate') this.gesture = { kind: 'rotate', original: only }
    else if (handle) this.gesture = { kind: 'resize', handle, original: only }
    else {
      const hit = this.itemAt(board)
      if (hit) {
        if (e.shiftKey) {
          if (this.selection.has(hit.id)) this.selection.delete(hit.id)
          else this.selection.add(hit.id)
        } else if (!this.selection.has(hit.id)) this.selection = new Set([hit.id])
        const originals = this.selected().filter((item) => !isLocked(item))
        if (originals.length) this.gesture = { kind: 'move', start: board, originals }
      } else {
        const before = e.shiftKey ? [...this.selection] : []
        if (!e.shiftKey) this.selection.clear()
        this.gesture = { kind: 'marquee', start: board, rect: { ...board, w: 0, h: 0 }, before }
      }
      this.emitState()
    }
    this.requestRender(false)
  }

  private onPointerMove(e: PointerEvent) {
    const screen = this.local(e)
    const board = this.view.toBoard(screen)
    const g = this.gesture
    if (!g) {
      this.setHover(this.tool === 'select' ? this.itemAt(board) : null)
      this.updateCursor(screen)
      return
    }
    if (g.kind === 'pan') {
      this.view.panBy(screen.x - g.last.x, screen.y - g.last.y)
      g.last = screen
      this.viewChanged()
      return
    }
    if (!this.downAt || Math.hypot(screen.x - this.downAt.x, screen.y - this.downAt.y) < DRAG_THRESHOLD) return

    switch (g.kind) {
      case 'move': {
        const dx = board.x - g.start.x
        const dy = board.y - g.start.y
        g.originals.forEach((o) => this.store.set(moveBy(o, dx, dy)))
        break
      }
      case 'connect':
        g.end = board
        break
      case 'end': {
        const target = this.targetAt(board)
        const end: ConnectorEnd = target && target.id !== this.otherEnd(g) ? { item: target.id, anchor: 'auto' } : board
        this.store.set({ ...g.original, data: { ...g.original.data, [g.key]: end } })
        break
      }
      case 'resize':
        // Shift keeps the proportions.
        this.store.set(this.fitHeight({ ...g.original, ...resize(g.original, g.handle, board, e.shiftKey) }))
        break
      case 'rotate':
        // Shift turns in steps of 15°.
        this.store.set({ ...g.original, rotation: rotation(g.original, board, e.shiftKey) })
        break
      case 'marquee': {
        g.rect = rectFrom(g.start, board)
        const inside = this.store.inRect(g.rect).filter((item) => contains(g.rect, this.store.box(item.id)!))
        this.selection = new Set([...g.before, ...inside.map((item) => item.id)])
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

    if (g.kind === 'move' || g.kind === 'resize' || g.kind === 'rotate' || g.kind === 'end') {
      const originals = g.kind === 'move' ? g.originals : [g.original]
      const fields = g.kind === 'move' ? ['x', 'y', 'data'] : g.kind === 'end' ? ['data'] : ['x', 'y', 'w', 'h', 'rotation']
      const patches = originals.map((o) => ({ id: o.id, before: pick(o, fields), after: pick(this.store.get(o.id)!, fields) }))
      if (moved) {
        this.history.record(new PatchItems(patches))
        this.changed()
      } else if (g.kind === 'move' && !e.shiftKey) {
        // A click on one item of a selection selects just that one.
        const hit = this.itemAt(this.view.toBoard(screen))
        if (hit) this.select([hit.id])
      }
    } else if (g.kind === 'create') this.create(moved ? g.rect : null, g.start)
    else if (g.kind === 'connect' && moved) this.connect(g.from, this.view.toBoard(screen))

    this.updateCursor(screen)
    this.requestRender(true)
    this.emitState()
  }

  private onDoubleClick(e: MouseEvent) {
    if (this.tool !== 'select') return
    const hit = this.itemAt(this.view.toBoard(this.local(e)))
    if (!hit) return
    if (isLocked(hit)) return this.select([hit.id])
    if (itemType(hit.type).textBox(hit)) this.editText(hit.id)
  }

  private onWheel(e: WheelEvent) {
    e.preventDefault()
    const screen = this.local(e)
    // Pinch on a trackpad arrives as a wheel with ctrl pressed.
    if (e.ctrlKey || e.metaKey) this.view.zoomAt(this.view.zoom * Math.exp(-e.deltaY * 0.01), screen)
    else if (e.shiftKey && !e.deltaX) this.view.panBy(-e.deltaY, 0)
    else this.view.panBy(-e.deltaX, -e.deltaY)
    this.viewChanged()
  }

  // ── Keyboard ──────────────────────────────────────────────────────────────

  private onKeyDown(e: KeyboardEvent) {
    const mod = e.ctrlKey || e.metaKey
    const key = e.key.toLowerCase()
    if (key === ' ') {
      this.spaceDown = true
      this.updateCursor()
    } else if (mod && key === 'z') {
      if (e.shiftKey) this.redo()
      else this.undo()
    } else if (mod && key === 'y') {
      this.redo()
    } else if (mod && key === 'a') {
      this.select(this.store.all().map((item) => item.id))
    } else if (key === 'delete' || key === 'backspace') {
      this.deleteSelection()
    } else if (key === 'escape') {
      if (this.tool !== 'select') this.setTool('select')
      else this.select([])
    } else if (key === 'enter') {
      const [only, ...rest] = this.selected()
      if (only && !rest.length && !isLocked(only) && itemType(only.type).textBox(only)) this.editText(only.id)
    } else if (key.startsWith('arrow')) {
      this.nudge(key, e.shiftKey ? NUDGE_FAR : NUDGE)
    } else if (!mod && (key === '+' || key === '=')) {
      this.zoomBy(1.25)
    } else if (!mod && key === '-') {
      this.zoomBy(0.8)
    } else if (!mod && key === '0') {
      this.zoomTo(1)
    } else if (!mod && key === '1') {
      this.fit()
    } else if (!mod && !e.altKey && TOOL_KEYS[key]) {
      const [tool, shape] = TOOL_KEYS[key]
      this.setTool(tool, shape ? { shape } : undefined)
    } else {
      return
    }
    e.preventDefault()
  }

  private nudge(key: string, step: number) {
    const dx = key === 'arrowleft' ? -step : key === 'arrowright' ? step : 0
    const dy = key === 'arrowup' ? -step : key === 'arrowdown' ? step : 0
    const patches = this.selected()
      .filter((item) => !isLocked(item))
      .map((item) => patchOf(item, moveBy(item, dx, dy)))
    if (patches.length) this.run(new PatchItems(patches))
  }

  // ── Helpers ───────────────────────────────────────────────────────────────

  /** A new item of the current tool: in the rectangle drawn, or at its own size centered on the click; then typing. */
  private create(rect: Rect | null, at: Point) {
    const definition = itemType(this.tool)
    const size = rect && rect.w >= MIN_SIZE && rect.h >= MIN_SIZE ? rect : null
    // A shape has its pack's size; one picked by key, the size its geometry was drawn for.
    const base = (definition.type === 'shape' && (this.options.size ?? shapeOf(this.options.shape)?.defaultSize)) || definition.defaultSize
    const w = size?.w ?? base.w
    const h = size?.h ?? base.h
    const item = this.fitHeight({
      id: newId(), type: this.tool, x: size?.x ?? at.x - w / 2, y: size?.y ?? at.y - h / 2, w, h, rotation: 0, z: this.store.topZ() + 1, data: definition.create(this.options),
    })
    this.run(new AddItems([item]))
    this.tool = 'select'
    this.editText(item.id)
  }

  /** A new connector from `from` to the item under `at`, or to the spot itself; then selected. */
  private connect(from: ConnectorEnd, at: Point) {
    const target = this.targetAt(at)
    const to: ConnectorEnd = target && !('item' in from && from.item === target.id) ? { item: target.id, anchor: 'auto' } : at
    const data = { ...itemType('connector').create(this.options), from, to }
    const item: BoardItem = { id: newId(), type: 'connector', x: 0, y: 0, w: 0, h: 0, rotation: 0, z: this.store.topZ() + 1, data }
    this.run(new AddItems([item]))
    this.tool = 'select'
    this.select([item.id])
  }

  /** The item a connector end can attach to under a board point: any but a connector. */
  private targetAt(p: Point): BoardItem | null {
    const hit = this.itemAt(p, (item) => !itemType(item.type).place)
    return hit
  }

  /** The item the other end of a connector being dragged is attached to. */
  private otherEnd(g: { key: 'from' | 'to'; original: BoardItem }): string | undefined {
    const other = g.original.data[g.key === 'from' ? 'to' : 'from'] as ConnectorEnd | undefined
    return other && 'item' in other ? other.item : undefined
  }

  private editText(id: string) {
    const item = this.store.get(id)
    if (!item) return
    this.select([id])
    this.host.onEditText(item)
  }

  /** The item with its height following its text, when its type wants that. */
  private fitHeight(item: BoardItem): BoardItem {
    if (!itemType(item.type).autoHeight) return item
    const h = textHeight(item, this.renderer.layout, this.renderer.measure, this.host.fontFamily)
    return h === item.h ? item : { ...item, h }
  }

  /** The patches with the heights their text items now need. */
  private fitHeights(patches: ItemPatch[]): ItemPatch[] {
    return patches.map((p) => {
      const item = this.store.get(p.id)
      if (!item || !itemType(item.type).autoHeight) return p
      const h = this.fitHeight({ ...item, ...p.after }).h
      return h === item.h ? p : { ...p, before: { ...p.before, h: item.h }, after: { ...p.after, h } }
    })
  }

  private run(command: Command) {
    this.history.run(command)
    this.changed()
  }

  /** After a command, undo or redo: drop ids that left the board, redraw, tell the host. */
  private changed() {
    for (const id of this.selection) if (!this.store.has(id)) this.selection.delete(id)
    this.requestRender(true)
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

  /** The topmost item under a board point (of those `which` takes), with a few screen pixels of tolerance. */
  private itemAt(p: Point, which: (item: BoardItem) => boolean = () => true): BoardItem | null {
    const tolerance = 4 / this.view.zoom
    const near = this.store.inRect({ x: p.x - tolerance, y: p.y - tolerance, w: tolerance * 2, h: tolerance * 2 })
    for (let i = near.length - 1; i >= 0; i--) {
      if (which(near[i]) && itemType(near[i].type).hitTest(near[i], toLocal(near[i], p), tolerance)) return near[i]
    }
    return null
  }

  private handleAt(item: BoardItem, screen: Point): HandleName | null {
    for (const [name, p] of Object.entries(this.renderer.handlePoints(this.view, item)) as [HandleName, Point][]) {
      if (Math.abs(p.x - screen.x) <= HANDLE_SIZE && Math.abs(p.y - screen.y) <= HANDLE_SIZE) return name
    }
    return null
  }

  private setHover(item: BoardItem | null) {
    if (item?.id === this.hover?.id) return
    this.hover = item
    this.requestRender(false)
  }

  private updateCursor(screen?: Point) {
    let cursor = 'default'
    if (this.gesture?.kind === 'pan') cursor = 'grabbing'
    else if (this.spaceDown) cursor = 'grab'
    else if (this.tool !== 'select') cursor = 'crosshair'
    else if (screen) {
      const [only, ...rest] = this.selected()
      const handle = only && !rest.length && !isLocked(only) ? this.handleAt(only, screen) : null
      if (handle) cursor = CURSORS[handle]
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
    const dragging = g?.kind === 'move' || g?.kind === 'resize' || g?.kind === 'rotate' || g?.kind === 'end'
    const live = !dragging ? [] : (g.kind === 'move' ? g.originals : [g.original]).map((o) => this.store.get(o.id)!).sort(byZ)
    // While dragging, the scene leaves the dragged items out once and the top layer draws them every frame.
    const hidden = new Set(live.map((item) => item.id))
    const key = [...hidden].join()
    if (this.sceneDirty || this.hiddenKey !== key) {
      this.renderer.drawScene(this.store, this.view, hidden)
      this.hiddenKey = key
      this.sceneDirty = false
    }
    const selected = this.selected()
    this.renderer.drawOverlay(this.view, {
      live,
      selected,
      handles: !g && selected.length === 1 && !isLocked(selected[0]),
      hover: g ? null : this.hover,
      marquee: g?.kind === 'marquee' || g?.kind === 'create' ? g.rect : null,
      sizing: g?.kind === 'resize' ? (this.store.get(g.original.id) ?? null) : null,
      drawing: g?.kind === 'connect' ? [this.connectStart(g.from, g.start), g.end] : null,
    })
  }

  /** Where a connector being drawn starts on screen: the middle of its item, or the spot. */
  private connectStart(from: ConnectorEnd, start: Point): Point {
    const item = 'item' in from ? this.store.get(from.item) : undefined
    return item ? { x: item.x + item.w / 2, y: item.y + item.h / 2 } : start
  }

  private emitState() {
    const box = union(this.selected().map((item) => bounds(item)))
    const state: EngineState = {
      tool: this.tool,
      shape: this.options.shape ?? 'basic.rectangle',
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

/** An item moved by (dx, dy): its box, or what its type moves (a connector's free ends). */
function moveBy(item: BoardItem, dx: number, dy: number): Partial<BoardItem> & BoardItem {
  const translate = itemType(item.type).translate
  return { ...item, ...(translate ? translate(item, dx, dy) : { x: item.x + dx, y: item.y + dy }) }
}

function pick(item: BoardItem, fields: string[]): Partial<BoardItem> {
  const source = item as unknown as Record<string, unknown>
  return Object.fromEntries(fields.map((key) => [key, source[key]])) as Partial<BoardItem>
}
