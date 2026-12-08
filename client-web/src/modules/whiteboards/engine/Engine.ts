import { registerBuiltins } from './builtins'
import { AddItems, History, PatchItems, RemoveItems, patchOf, type Command } from './commands'
import { bounds, contains, rectFrom, toLocal, union, type Point, type Rect } from './geometry'
import type { EngineHost, EngineState, ToolName } from './host'
import { linkAt } from './items/drawText'
import { newId, parseDocument, type BoardDocument, type BoardItem, type RichText } from './model'
import { itemType } from './registry'
import { HANDLE_SIZE, Renderer, type Handle } from './renderer'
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
    return { ...this.extras, version: 1, items: this.store.all() }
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

  deleteSelection(): void {
    const items = this.selected()
    if (!items.length) return
    this.selection.clear()
    this.run(new RemoveItems(items))
  }

  /** Sets a style field (fill, stroke, fontSize) on every selected item that offers it. */
  setStyle(key: string, value: string): void {
    const patches = this.selected()
      .filter((item) => itemType(item.type).styles.includes(key as never))
      .map((item) => patchOf(item, { style: { ...(item.style as object), [key]: value } }))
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
    if (!item || JSON.stringify(item.text ?? []) === JSON.stringify(text)) return
    this.run(new PatchItems([patchOf(item, { text })]))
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
    if (this.tool !== 'select') {
      this.gesture = { kind: 'create', start: board, rect: { ...board, w: 0, h: 0 } }
      return
    }

    const single = this.selected()
    const handle = single.length === 1 ? this.handleAt(single[0], screen) : null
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
      this.setHover(this.tool === 'select' ? this.itemAt(board) : null)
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
        g.originals.forEach((o) => this.store.set({ ...o, x: o.x + dx, y: o.y + dy }))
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
    if (g.kind !== 'marquee' && g.kind !== 'create') this.emitState()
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
        const patches = originals.map((o) => {
          const now = this.store.get(o.id)!
          return { id: o.id, before: { x: o.x, y: o.y, w: o.w, h: o.h, rotation: o.rotation }, after: { x: now.x, y: now.y, w: now.w, h: now.h, rotation: now.rotation } }
        })
        if (moved) {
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
    if (items.length) this.run(new PatchItems(items.map((item) => patchOf(item, { x: item.x + dx, y: item.y + dy }))))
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
  private itemAt(p: Point): BoardItem | null {
    const tolerance = 4 / this.view.zoom
    const near = this.store.inRect({ x: p.x - tolerance, y: p.y - tolerance, w: tolerance * 2, h: tolerance * 2 })
    for (let i = near.length - 1; i >= 0; i--) {
      const item = near[i]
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
      const handle = only ? this.handleAt(only, screen) : null
      if (handle) cursor = CURSORS[handle]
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
    const moved = !!g && (g.kind === 'move' || g.kind === 'resize' || g.kind === 'rotate')
    const live = moved ? (g.kind === 'move' ? g.originals : [g.original]).map((o) => this.store.get(o.id)!).filter(Boolean) : []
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
    this.renderer.drawOverlay(this.view, {
      live,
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

