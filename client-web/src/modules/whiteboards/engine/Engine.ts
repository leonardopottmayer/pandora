import { registerBuiltins } from './builtins'
import { CLIPBOARD_TYPE, copyOf, deserialize, pasted, serialize, textOf } from './clipboard'
import { AddItems, Batch, History, PatchItems, RemoveItems, patchOf, type Command, type ItemPatch } from './commands'
import { bounds, center, contains, intersects, rectFrom, rotate, toLocal, union, type Point, type Rect } from './geometry'
import type { EngineHost, EngineState, ToolName, UploadedImage } from './host'
import { bendHandles, flatWaypoints, sidePort, waypointIndex, waypointsOf, type BendHandle, type ConnectorEnd, type Routing } from './items/connector/routing'
import { placementOf } from './items/connector/connector'
import { exportRegion, type ExportSource } from './export/export'
import { linkAt, textLayout } from './items/drawText'
import { frameView, presentOrder } from './present'
import { textHeight } from './items/text/text'
import { titleRect } from './items/frame/frame'
import { laneHeader, lanesOf, poolHeader, titleAt, type Lane } from './items/swimlane/swimlane'
import { penItem, simplified, smoothed } from './items/pen/pen'
import { Minimap } from './minimap'
import { BASE_LAYER, isLocked, linkOf, newId, parseDocument, plainText, richText, savedItem, type BoardDocument, type BoardItem, type BoardLayer, type BoardSettings, type RichText } from './model'
import { brandColor, onIconSet } from './icons'
import { onHighlighter } from './highlight'
import { TURN_MS, turnedTo } from './items/card/card'
import { cellAt, cellKey, cellOf, cellRect, cellsOf } from './items/grid/grid'
import { isPlaced, itemType, MAIN_SLOT, parentOf, shapeOf, slotTextOf, stylesOf, textKeyOf, withSlotText, type Side, type TextFit } from './registry'
import { ANCHOR_HIT, FOLD_OFFSET, FOLD_RADIUS, foldPoint, HANDLE_SIZE, LINK_RADIUS, linkMarkAt, Renderer, type Handle } from './renderer'
import { findMatches, folded, readingOrder, type ListNode } from './order'
import { toolShortcut } from './shortcuts'
import { ItemStore, byOrder, layer } from './store'
import { align, distribute, snap, stepOrder, type AlignWay, type DistributeWay, type Guide, type Shift } from './tools/arrange'
import { MIN_SIZE, resize, rotation } from './tools/transform'
import { familyOf, valignOf, type VAlign } from './textLayout'
import { Viewport } from './viewport'
import { balanceBoth, BRANCH_COLORS, canBeNode, layoutOf, LEVEL_ACROSS, newNodePlace, rootOf, treeMoves, treeParentOf, type TreeLayout } from './tree'

type Gesture =
  | { kind: 'pan'; last: Point }
  /**
   * Moving the selection: `originals` is everything that moves (members of frames and groups included), `roots` what
   * was selected, `others` the boxes to snap to, `added` the copies an Alt-drag made.
   */
  | { kind: 'move'; start: Point; originals: BoardItem[]; roots: string[]; box: Rect; others: Rect[]; frame: BoardItem | null; added: BoardItem[] | null }
  | { kind: 'resize'; handle: Exclude<Handle, 'rotate'>; original: BoardItem }
  | { kind: 'rotate'; original: BoardItem }
  /** Dragging the line between lane `index` and the next one of a swimlane (spec Q7 D2). */
  | { kind: 'divider'; original: BoardItem; index: number }
  | { kind: 'marquee'; start: Point; rect: Rect; additive: boolean; before: string[] }
  | { kind: 'create'; start: Point; rect: Rect }
  /** Drawing a new connector: from where the drag started to the pointer, attached where it is over an item. */
  | { kind: 'connect'; from: ConnectorEnd; to: ConnectorEnd; source: string | null; target: BoardItem | null }
  /** Dragging one end of a selected connector, to attach it elsewhere or let it go. */
  | { kind: 'end'; side: 'from' | 'to'; original: BoardItem; target: BoardItem | null }
  /**
   * Bending a selected connector (W2): moving waypoint `index` (a new one when the drag started on a stretch);
   * `axis` keeps an elbow's stretch moving sideways only, `others` are the boxes to snap to.
   */
  | { kind: 'bend'; original: BoardItem; index: number; axis: 'x' | 'y' | null; start: Point; others: Rect[]; added: boolean }
  /** Drawing a stroke with the pen: its points so far, in board units. */
  | { kind: 'draw'; points: Point[] }
  /** Erasing: the strokes touched so far, hidden until the pointer lifts (spec Q5 D4). */
  | { kind: 'erase'; ids: Set<string>; last: Point }

/** The item type the connector tool draws. */
const CONNECTOR = 'connector'
/** The item type Ctrl+G makes. */
const GROUP = 'group'
const SIDES: Side[] = ['top', 'right', 'bottom', 'left']
/** How far outside its side a hover dot sits, in screen pixels. */
const DOT_OFFSET = 14
/** How far a quick-add copy lands from its item, in board units (W2 D1), and how many places past others it tries. */
const QUICK_GAP = 80
/** Room kept around an item panned into view, in screen pixels. */
const REVEAL_MARGIN = 48
const QUICK_TRIES = 10
const OPPOSITE: Record<Side, Side> = { top: 'bottom', bottom: 'top', left: 'right', right: 'left' }

const DRAG_THRESHOLD = 3
/** How near another item's edge or center snapping catches, in screen pixels (spec Q4). */
const SNAP = 6
/** How far a duplicate or a paste without a pointer lands from the original, in board units. */
const PASTE_OFFSET = 20
/** The box an image takes while it uploads, and the longest side a new image gets, in board units (spec Q5). */
const UPLOAD_BOX = { w: 400, h: 300 }
const IMAGE_FIT = 800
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
  /** The icon the icon tool places (W4). */
  private icon = 'lucide:circle'
  private pen = { stroke: 'black', strokeWidth: 'm' }
  /** The size the frame tool places with a click (W1); null to draw one. */
  private framePreset: { w: number; h: number } | null = null
  /** The style Ctrl+Alt+C copied (W1). */
  private copiedStyle: Record<string, unknown> | null = null
  /** The layer new items go to (W5 D3); not saved. */
  private activeLayer = BASE_LAYER
  /** The find match shown now (W5 D1). */
  private found: string | null = null
  /** The last query found (W5 D1): a match only on a card's back turns it (W6). */
  private query = ''
  /** The grid cell picked by a click on a selected grid (W6): rows and columns are added and removed around it. */
  private cell: { id: string; row: number; column: number } | null = null
  /** The views before following item links, the last on top (W5 D2). */
  private backStack: { x: number; y: number; zoom: number }[] = []
  /** The items getting a link to the next item clicked ("Link to item…", W5 D2); null when not picking. */
  private linking: string[] | null = null
  private readonly uploads = new Map<number, Rect & { progress: number }>()
  private uploadKey = 0
  private minimap: Minimap | null = null
  private gesture: Gesture | null = null
  private downAt: Point | null = null
  private hover: BoardItem | null = null
  /** The connection dot under the pointer, whose quick-add copy shows faded (W2). */
  private hoverDot: { item: BoardItem; side: Side } | null = null
  private guides: Guide[] = []
  /** Where the pointer last was over the board, for pasting there. */
  private pointer: Point | null = null
  private spaceDown = false
  private sceneDirty = true
  private frame = 0
  private readonly resizeObserver: ResizeObserver
  private readonly cleanup: (() => void)[] = []

  private readonly container: HTMLElement
  private readonly host: EngineHost

  /** A board looked at, not edited (an earlier version, W8): the pointer pans, links work, nothing changes it. */
  readonly readOnly: boolean

  constructor(container: HTMLElement, host: EngineHost, document: BoardDocument, options: { readOnly?: boolean } = {}) {
    this.container = container
    this.host = host
    this.readOnly = !!options.readOnly
    registerBuiltins()
    const { items, ...extras } = parseDocument(document)
    this.extras = extras
    this.store = new ItemStore(items)
    // Every change lays the trees out again, in the same undo step (W3 D2).
    this.history = new History(this.store, (store) => {
      const moves = treeMoves(store)
      return moves.length ? new PatchItems(moves) : null
    })
    this.renderer = new Renderer(container, host, () => this.requestRender(true))
    // An icon set arriving draws the icons that waited for it (W4 D3); the highlighter, the code blocks' colors (W6).
    this.cleanup.push(onIconSet(() => this.requestRender(true)))
    this.cleanup.push(onHighlighter(() => this.requestRender(true)))
    // Heights worked out from content (a grid's rows, a code block's lines, W6) as this browser lays them out; an agent
    // only guesses them. Not a change: nothing is saved until the board is edited.
    for (const item of this.store.all()) if (itemType(item.type).fitHeight) this.store.set(this.fitHeight(item))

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
    on('copy', (e) => this.onCopy(e, false))
    on('cut', (e) => this.onCopy(e, true))
    on('paste', (e) => this.onPaste(e))
    on('dragover', (e) => {
      if (e.dataTransfer?.types.includes('Files')) e.preventDefault()
    })
    on('drop', (e) => {
      const files = imageFiles(e.dataTransfer?.files)
      if (!files.length || this.readOnly) return
      e.preventDefault()
      this.uploadImages(files, this.view.toBoard(this.local(e)))
    })
    on('keyup', (e) => {
      if (e.key === ' ') this.spaceDown = false
      this.updateCursor()
    })

    this.resizeObserver = new ResizeObserver(() => this.resize())
    this.resizeObserver.observe(container)
    this.renderer.background = this.boardSettings().background ?? null
    this.renderer.lineJumps = !!this.boardSettings().lineJumps
    this.applyLayers()
    this.resize()
    this.home()
  }

  // ── Public API ────────────────────────────────────────────────────────────

  getDocument(): BoardDocument {
    return { ...this.extras, version: 1, items: this.store.all().map(savedItem) }
  }

  get itemCount(): number {
    return this.store.size
  }

  /** Picks a tool; `shape` is the shape the shape tool places, or the icon the icon tool places (W4). */
  setTool(tool: ToolName, shape?: string): void {
    this.tool = tool
    if (shape && tool === 'icon') this.icon = shape
    else if (shape) this.shape = shape
    this.updateCursor()
    this.emitState()
  }

  /** Sets what the pen draws with: `stroke` (a color) or `strokeWidth` (s, m, l). */
  setPen(key: 'stroke' | 'strokeWidth', value: string): void {
    this.pen = { ...this.pen, [key]: value }
    this.emitState()
  }

  /** The size the frame tool places with a click (W1), or null to drag one out. */
  setFramePreset(size: { w: number; h: number } | null): void {
    this.framePreset = size
  }

  /** The board's own settings (W1 D4). */
  boardSettings(): BoardSettings {
    return (this.extras.board as BoardSettings | undefined) ?? {}
  }

  /** The board's background color; `none` follows the theme. Saved, not undone. */
  setBackground(color: string): void {
    this.setBoard({ background: color === 'none' ? undefined : color })
  }

  /** Makes what is on screen now the board's initial view, or clears it (W1 D4). */
  /** Turns line jumps on or off for the board (W2 D4). Saved, not undone. */
  setLineJumps(on: boolean): void {
    this.setBoard({ lineJumps: on || undefined })
  }

  setInitialView(on: boolean): void {
    const v = this.view.visible(this.renderer.width, this.renderer.height)
    const round = (n: number) => Math.round(n * 100) / 100
    this.setBoard({ view: on ? { x: round(v.x), y: round(v.y), w: round(v.w), h: round(v.h) } : undefined })
  }

  /** Shows the board's initial view whole, else every item. */
  home(): void {
    const view = this.boardSettings().view
    if (!view) return this.fit()
    Object.assign(this.view, frameView(view, this.renderer.width, this.renderer.height, 0))
    this.viewChanged()
  }

  /** Locks the selection, or unlocks it when all of it is locked (W1 D2); a group through its members. One undo step. */
  toggleLock(): void {
    const items = this.styledItems(true)
    if (!items.length) return
    const lock = items.some((item) => !isLocked(item))
    this.run(new PatchItems(items.map((item) => patchOf(item, { locked: lock || undefined }))))
  }

  /** Keeps the first selected item's style, to paste on others (W1). */
  copyStyle(): void {
    const [first] = this.styledItems(true)
    if (!first) return
    this.copiedStyle = { ...(first.style as object), ...(typeof first.routing === 'string' ? { routing: first.routing } : {}) }
    this.emitState()
  }

  /** Gives the selected items the copied style, each only the keys its type offers; one undo step. */
  pasteStyle(): void {
    const copied = this.copiedStyle
    if (!copied) return
    const patches = this.styledItems().flatMap((item) => {
      const keys = stylesOf(item).filter((key) => key in copied)
      if (!keys.length) return []
      const after: Partial<BoardItem> = { style: { ...(item.style as object) } }
      for (const key of keys) {
        if (key in item) after[key] = copied[key]
        else (after.style as Record<string, unknown>)[key] = copied[key]
      }
      return [patchOf(item, after)]
    })
    if (patches.length) this.run(new PatchItems(this.fitHeights(patches)))
  }

  /** Takes the bends out of the selected connectors (W2): their path is the routing's own again. */
  resetPath(): void {
    const patches = this.styledItems()
      .filter((item) => waypointsOf(item).length)
      .map((item) => patchOf(item, { waypoints: undefined }))
    if (patches.length) this.run(new PatchItems(patches))
  }

  /** Swaps the ends of the selected connectors (W1): the line keeps its arrows, now pointing the other way. */
  swapEnds(): void {
    const patches = this.styledItems()
      .filter((item) => itemType(item.type).ends)
      .map((item) => patchOf(item, { from: item.to, to: item.from }))
    if (patches.length) this.run(new PatchItems(patches))
  }

  /**
   * Gives the selected items a size (W1 presets): a frame or a swimlane keeps its top-left corner, anything else its
   * center. One undo step; members a frame no longer covers leave it.
   */
  /** The layout of the selected tree root (W3), or null when the selection is not one root. */
  treeLayout(): TreeLayout | null {
    const [only, ...rest] = this.selected()
    return only && !rest.length && !treeParentOf(only) && this.store.childrenOf(only.id).length ? layoutOf(only) : null
  }

  setTreeLayout(layout: TreeLayout): void {
    const [only] = this.selected()
    if (!only || !this.treeLayout() || this.store.isLocked(only) || layoutOf(only) === layout) return
    const sides = layout === 'both' ? balanceBoth(only, this.store.childrenOf(only.id)) : []
    this.run(new PatchItems([patchOf(only, { treeLayout: layout }), ...sides]))
  }

  /** What Tab and Enter do while an item's text is edited (W3 D6): add a child, and a sibling when it is in a tree. */
  treeKeys(id: string): { child: boolean; sibling: boolean } {
    const item = this.store.get(id)
    const child = !!item && this.canBranch(item)
    return { child, sibling: child && (!!treeParentOf(item!) || this.store.childrenOf(id).length > 0) }
  }

  /**
   * Adds a node (W3): a child of the item, or a sibling right after it (a child when it is a root), with the parent's
   * shape, size and style (the catalog's next shape, D4's branch color), selected and in text editing; one undo step.
   */
  addTreeNode(id: string, kind: 'child' | 'sibling'): void {
    const item = this.store.get(id)
    if (!item || !this.canBranch(item)) return
    const parent = kind === 'sibling' ? (this.store.get(treeParentOf(item) ?? '') ?? item) : item
    const after = parent === item ? null : item
    const root = rootOf(parent, (other) => this.store.get(other))
    const commands: Command[] = []
    if (!root.treeLayout) {
      const layout: TreeLayout = typeof root.shape === 'string' && root.shape.startsWith('org.') ? 'down' : 'right'
      commands.push(new PatchItems([patchOf(root, { treeLayout: layout })]))
    }
    const node = this.treeNode(parent, after, commands.length ? { ...root, ...(commands[0] as PatchItems).patches[0].after } : root)
    commands.push(new AddItems([node]))
    this.hoverDot = null
    this.run(commands.length === 1 ? commands[0] : new Batch(commands))
    this.reveal(node.id)
    this.editText(node.id)
  }

  /** Pans just enough to show an item whole, with a margin (a new tree node past the edge of the screen). */
  private reveal(id: string) {
    const box = this.store.box(id)
    if (!box) return
    const v = this.view.visible(this.renderer.width, this.renderer.height)
    const m = REVEAL_MARGIN / this.view.zoom
    const shift = (at: number, size: number, from: number, room: number) =>
      at < from + m ? from + m - at : at + size > from + room - m ? from + room - m - (at + size) : 0
    const dx = shift(box.x, box.w, v.x, v.w)
    const dy = shift(box.y, box.h, v.y, v.h)
    if (!dx && !dy) return
    this.view.panBy(dx * this.view.zoom, dy * this.view.zoom)
    this.viewChanged()
  }

  resizeSelection(w: number, h: number): void {
    const items = this.selected().filter((item) => this.hasHandles(item))
    if (!items.length) return
    const command = new PatchItems(
      items.map((item) => patchOf(item, isBoxContainer(item) ? { w, h } : { x: item.x + (item.w - w) / 2, y: item.y + (item.h - h) / 2, w, h })),
    )
    command.apply(this.store)
    this.commit([command], [], new Set(), items.flatMap((item) => this.leaving(item.id)))
  }

  /**
   * Uploads image files through the host and puts each on the board when it arrives (spec Q5): at `at` (board units),
   * else the pointer or the view's center, a grey box with the progress meanwhile.
   */
  uploadImages(files: File[], at?: Point): void {
    const where = at ?? this.pointer ?? this.view.toBoard({ x: this.renderer.width / 2, y: this.renderer.height / 2 })
    const added: string[] = []
    files.forEach((file, i) => {
      const key = ++this.uploadKey
      const box = { x: where.x - UPLOAD_BOX.w / 2 + i * PASTE_OFFSET, y: where.y - UPLOAD_BOX.h / 2 + i * PASTE_OFFSET, ...UPLOAD_BOX }
      this.uploads.set(key, { ...box, progress: 0 })
      this.requestRender(false)
      this.host
        .uploadImage(file, (progress) => {
          const upload = this.uploads.get(key)
          if (upload) upload.progress = progress
          this.requestRender(false)
        })
        .catch(() => null)
        .then((image) => {
          this.uploads.delete(key)
          this.requestRender(false)
          if (!image) return
          const item = this.imageItem(image, center(box))
          this.addItems([item])
          added.push(item.id)
          this.select(added)
        })
    })
  }

  /** Shows or hides the minimap (spec Q5). */
  setMinimap(on: boolean): void {
    if (on && !this.minimap) {
      this.minimap = new Minimap(
        this.container,
        this.store,
        this.host,
        () => this.view.visible(this.renderer.width, this.renderer.height),
        (p) => {
          this.view.x = p.x - this.renderer.width / 2 / this.view.zoom
          this.view.y = p.y - this.renderer.height / 2 / this.view.zoom
          this.viewChanged()
        },
      )
    } else if (!on && this.minimap) {
      this.minimap.destroy()
      this.minimap = null
    }
  }

  /** The bytes the decoded images hold, for the measurements. */
  get imageBytes(): number {
    return this.renderer.images.usedBytes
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

  /**
   * Deletes the selection, what frames and groups among it hold (spec Q4 D4), the connectors attached to any of it
   * (Q3 D3) and the groups it leaves empty, as one undo step.
   */
  deleteSelection(): void {
    const roots = this.unlocked([...this.selection])
    const ids = new Set([...roots, ...this.store.descendants(roots)])
    // A tree node goes with its subtree (W3 D5).
    for (const id of this.store.subtree(ids)) ids.add(id)
    if (!ids.size) return
    for (const id of this.store.hangingOn(ids)) ids.add(id)
    for (let grew = true; grew; ) {
      grew = false
      for (const id of ids) {
        const parent = this.store.get(parentOf(this.store.get(id)!) ?? '')
        if (parent && !ids.has(parent.id) && this.isGroup(parent) && this.store.membersOf(parent.id).every((m) => ids.has(m))) {
          ids.add(parent.id)
          grew = true
        }
      }
    }
    for (const id of ids) this.selection.delete(id)
    this.run(new RemoveItems([...ids].map((id) => this.store.get(id)!)))
  }

  /** The selected items, groups replaced by their members: what the style panel styles; locked ones only when asked. */
  styledItems(locked = false): BoardItem[] {
    return this.selected()
      .flatMap((item) =>
        this.isGroup(item) ? this.store.descendants([item.id]).map((id) => this.store.get(id)!).filter((i) => !this.isGroup(i)) : [item],
      )
      .filter((item) => locked || !this.store.isLocked(item))
  }

  /**
   * Sets a style field on every selected item that offers it: in its `style`, or at the top of the item when the
   * type keeps it there (a connector's `routing`).
   */
  setStyle(key: string, value: string | number | boolean): void {
    const patches = this.styledItems()
      .filter((item) => stylesOf(item).includes(key as never))
      .map((item) => {
        if (!(key in item)) return patchOf(item, { style: { ...(item.style as object), [key]: value } })
        // A new routing drops the bends (W2 D3).
        return patchOf(item, key === 'routing' && item.routing !== value && item.waypoints ? { [key]: value, waypoints: undefined } : { [key]: value })
      })
    if (patches.length) this.run(new PatchItems(this.fitHeights(patches)))
  }

  /** Puts the selected logos back in their brand colors (W4 D4). */
  resetBrandColors(): void {
    const patches = this.styledItems()
      .filter((item) => item.type === 'icon' && brandColor(String(item.icon)))
      .map((item) => patchOf(item, { style: { ...(item.style as object), fill: brandColor(String(item.icon)) } }))
    if (patches.length) this.run(new PatchItems(patches))
  }

  bringToFront(): void {
    let z = this.store.topZ()
    const items = this.block().sort((a, b) => a.z - b.z)
    if (items.length) this.run(new PatchItems(items.map((item) => patchOf(item, { z: ++z }))))
  }

  sendToBack(): void {
    let z = this.store.bottomZ()
    const items = this.block().sort((a, b) => b.z - a.z)
    if (items.length) this.run(new PatchItems(items.map((item) => patchOf(item, { z: --z }))))
  }

  /** Moves the selection one step up or down: past the next item it overlaps (spec Q4). */
  orderStep(up: boolean): void {
    const block = this.block().filter((item) => !this.isGroup(item))
    if (!block.length) return
    const level = layer(block[0])
    const all = this.store.all().filter((item) => !this.isGroup(item) && layer(item) === level)
    const zs = stepOrder(all, new Set(block.map((item) => item.id)), (id) => this.store.box(id)!, up)
    if (zs.size) this.run(new PatchItems([...zs].map(([id, z]) => patchOf(this.store.get(id)!, { z }))))
  }

  /** Lines up the selected items (two or more) by their boxes. */
  align(way: AlignWay): void {
    const boxes = this.rootBoxes()
    if (boxes.size >= 2) this.shiftRoots(align(boxes, way))
  }

  /** Spaces the selected items (three or more) evenly. */
  distribute(way: DistributeWay): void {
    const boxes = this.rootBoxes()
    if (boxes.size >= 3) this.shiftRoots(distribute(boxes, way))
  }

  /** Puts the selection (two or more items, no frames) in a new group, selected. */
  group(): void {
    const items = this.selected().filter((item) => !isBoxContainer(item) && !this.store.isLocked(item))
    if (items.length < 2) return
    const parents = new Set(items.map(parentOf))
    const parent = parents.size === 1 ? [...parents][0] : undefined
    const group: BoardItem = { id: newId(), type: GROUP, x: 0, y: 0, w: 1, h: 1, rotation: 0, z: Math.max(...items.map((i) => i.z)) }
    if (parent) group.parent = parent
    this.run(new Batch([new AddItems([group]), new PatchItems(items.map((item) => patchOf(item, { parent: group.id })))]))
    this.select([group.id])
  }

  /** Dissolves the selected groups; their members go to the group's own parent and stay selected. */
  ungroup(): void {
    const groups = this.selected().filter((item) => this.isGroup(item))
    if (!groups.length) return
    const members = groups.flatMap((g) => this.store.membersOf(g.id).map((id) => this.store.get(id)!))
    const patches = members.map((m) => patchOf(m, { parent: parentOf(this.store.get(parentOf(m)!)!) }))
    this.run(new Batch([new PatchItems(patches), new RemoveItems(groups)]))
    this.select(members.map((m) => m.id))
  }

  /** A copy of the selection 20 units right and down, selected. */
  duplicate(): void {
    if (this.selection.size) this.paste(copyOf([...this.selection], this.store), false)
  }

  /** The title the title input wrote back (a swimlane's `lane`'s, given its index); one undo step, nothing when unchanged. */
  setTitle(id: string, title: string, lane?: number): void {
    const item = this.store.get(id)
    if (!item) return
    if (lane === undefined) {
      if (item.title !== title) this.run(new PatchItems([patchOf(item, { title })]))
      return
    }
    const lanes = lanesOf(item)
    if (lanes[lane] && lanes[lane].title !== title) this.setPool(id, { lanes: lanes.map((l, i) => (i === lane ? { ...l, title } : l)) })
  }

  /** Where the title input goes on screen: a frame's band above it, a swimlane's title strip or a lane's. */
  titleFrame(id: string, lane?: number): Rect | null {
    const item = this.store.get(id)
    if (!item) return null
    if (itemType(item.type).container !== 'pool') return this.view.rectToScreen(titleRect(item, this.view.zoom))
    const r = lane === undefined ? poolHeader(item) : laneHeader(item, lane)
    return this.view.rectToScreen({ x: item.x + r.x, y: item.y + r.y, w: r.w, h: r.h })
  }

  /** Changes a swimlane's lanes or direction; one undo step. */
  setPool(id: string, fields: { lanes?: Lane[]; direction?: 'horizontal' | 'vertical' }): void {
    const item = this.store.get(id)
    if (item && itemType(item.type).container === 'pool') this.run(new PatchItems([patchOf(item, fields)]))
  }

  /** The text the editor wrote back, to the main text or a section (`slot`); one undo step, nothing when unchanged. */
  setText(id: string, text: RichText, slot = MAIN_SLOT): void {
    const item = this.store.get(id)
    if (!item) return
    if (this.store.isLocked(item)) return
    const definition = itemType(item.type)
    // A free text item left empty goes away, as in other boards (W1).
    if (slot === MAIN_SLOT && definition.autoHeight && !definition.fitHeight && !text.length) return this.run(new RemoveItems([item]))
    if (JSON.stringify(slotTextOf(item, slot) ?? []) === JSON.stringify(text)) return
    this.run(new PatchItems(this.fitHeights([patchOf(item, withSlotText(item, slot, text))])))
  }

  /** Hides an item's text (or one section's) on the canvas while the HTML editor shows it. */
  setEditing(id: string | null, slot = MAIN_SLOT): void {
    this.renderer.editing = id ? { id, slot } : null
    this.requestRender(true)
  }

  /**
   * Where the HTML text editor goes: the item's unrotated rectangle on screen, the rotation to apply around its
   * center, the text box inside it in board units (multiply by zoom), where the text sits in it (a section and free
   * text from the top), the size and family it is drawn with (an `auto` size as it fits now), and whether the box
   * grows with the text (free text, W1 D1).
   */
  editorFrame(
    id: string,
    slot = MAIN_SLOT,
  ): { rect: Rect; rotation: number; zoom: number; text: Rect; top: boolean; valign: VAlign; size: number; family: string; grow: boolean } | null {
    const item = this.store.get(id)
    if (!item) return null
    const text = slot === MAIN_SLOT ? itemType(item.type).textBox(item) : itemType(item.type).sections?.(item, this.textFit()).find((s) => s.key === slot)?.box
    if (!text) return null
    const grow = !!itemType(item.type).autoHeight
    const top = slot !== MAIN_SLOT || grow
    const content = slot === MAIN_SLOT ? undefined : slotTextOf(item, slot)
    const { size } = textLayout(item, text, this.renderer.layout, this.renderer.measure, this.host.fontFamily, content)
    return {
      rect: this.view.rectToScreen(item), rotation: item.rotation, zoom: this.view.zoom, text, top, grow, size,
      valign: top ? 'top' : valignOf(item.style), family: familyOf(item.style, this.host.fontFamily),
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
    const all = union(this.store.visible().map((item) => this.store.box(item.id)!))
    if (all) this.view.fit(all, this.renderer.width, this.renderer.height)
    else {
      this.view.zoom = 1
      this.view.x = -this.renderer.width / 2
      this.view.y = -this.renderer.height / 2
    }
    this.viewChanged()
  }

  /** The board's frames in presenting order (spec Q6). */
  frames(): BoardItem[] {
    return presentOrder(this.store.visible().filter((item) => itemType(item.type).container === 'frame'))
  }

  /** Puts the frames in this order (one undo step): each gets its place, from 1. */
  setFrameOrder(ids: string[]): void {
    const patches = ids.flatMap((id, i) => {
      const item = this.store.get(id)
      return item && item.order !== i + 1 ? [patchOf(item, { order: i + 1 })] : []
    })
    if (patches.length) this.run(new PatchItems(patches))
  }

  /** Shows a frame: whole and as big as it fits when presenting, else as `fit` would. */
  showFrame(id: string, present = false): void {
    const frame = this.store.get(id)
    if (!frame) return
    if (present) Object.assign(this.view, frameView(frame, this.renderer.width, this.renderer.height))
    else this.view.fit(frame, this.renderer.width, this.renderer.height)
    this.viewChanged()
  }

  /** The link at a screen point (CSS pixels in the container), for present mode's clicks: a safe URL or `item:{id}`. */
  linkAtScreen(screen: Point): string | null {
    return this.linkAt(this.view.toBoard(screen), screen)
  }

  /** The frame an item is in, or the item itself when it is a frame (present mode follows item links to it, W5). */
  frameOf(id: string): string | null {
    for (let at = this.store.get(id); at; at = this.store.get(parentOf(at) ?? '')) if (itemType(at.type).container === 'frame') return at.id
    return null
  }

  /**
   * What to export (spec Q6): the whole board, the selected frame, or the selection with what its frames and groups
   * hold; drawn with `host` (the light theme). Null when there is nothing.
   */
  exportSource(what: 'board' | 'frame' | 'selection', host: EngineHost): ExportSource | null {
    let region: Rect | null
    let keep: Set<string> | null = null
    if (what === 'board') region = exportRegion(this.store.visible().map((item) => this.store.box(item.id)!))
    else if (what === 'frame') {
      const frame = this.selectedFrame()
      region = frame && exportRegion([frame])
    } else {
      keep = new Set([...this.selection, ...this.store.descendants(this.selection)].filter((id) => !this.store.isHidden(id)))
      region = exportRegion([...keep].map((id) => this.store.box(id)).filter((box): box is Rect => !!box))
    }
    if (!region) return null
    const items = this.store.inRect(region).filter((item) => !keep || keep.has(item.id))
    return { items, region, host, layout: this.renderer.layout, measure: this.renderer.measure, lineJumps: this.boardSettings().lineJumps }
  }

  /** One source per frame, in presenting order, for a PDF of the board. */
  frameSources(host: EngineHost): ExportSource[] {
    return this.frames().map((frame) => {
      const region = exportRegion([frame])!
      return { items: this.store.inRect(region), region, host, layout: this.renderer.layout, measure: this.renderer.measure, lineJumps: this.boardSettings().lineJumps }
    })
  }

  /** The one frame selected (or the frame of the one item selected), if any. */
  selectedFrame(): BoardItem | null {
    const [only, ...rest] = this.selected()
    if (!only || rest.length) return null
    if (itemType(only.type).container === 'frame') return only
    const parent = parentOf(only) && this.store.get(parentOf(only)!)
    return parent && itemType(parent.type).container === 'frame' ? parent : null
  }

  /** Redraws everything, for when the host's colors or fonts changed (theme switch, a font loaded). */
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
    this.minimap?.destroy()
    this.renderer.images.clear()
    this.renderer.scene.remove()
    this.renderer.overlay.remove()
  }

  // ── Layers, find, links (W5) ─────────────────────────────────────────────

  /** The board's layers in panel order, the base layer always there (first when the board names none). */
  layers(): BoardLayer[] {
    const listed = this.boardSettings().layers ?? []
    return listed.some((layer) => layer.id === BASE_LAYER) ? listed : [{ id: BASE_LAYER }, ...listed]
  }

  /** Replaces the board's layers (saved, not undone); a layer left out takes its items to the base layer, one undo step. */
  setLayers(layers: BoardLayer[]): void {
    const kept = new Set(layers.map((layer) => layer.id))
    const moved = this.store.all().filter((item) => typeof item.layer === 'string' && !kept.has(item.layer))
    if (moved.length) this.run(new PatchItems(moved.map((item) => patchOf(item, { layer: undefined }))))
    if (!kept.has(this.activeLayer)) this.activeLayer = BASE_LAYER
    const bare = layers.length === 1 && layers[0].id === BASE_LAYER && !layers[0].hidden && !layers[0].locked
    this.setBoard({ layers: layers.length && !bare ? layers : undefined })
  }

  /** The layer new items go to. */
  setActiveLayer(id: string): void {
    this.activeLayer = this.layers().some((layer) => layer.id === id) ? id : BASE_LAYER
    this.emitState()
  }

  /** Puts the selected items (a group's members) on a layer; one undo step. */
  moveToLayer(id: string): void {
    const layer = id === BASE_LAYER ? undefined : id
    const patches = this.styledItems(true)
      .filter((item) => item.layer !== layer)
      .map((item) => patchOf(item, { layer }))
    if (patches.length) this.run(new PatchItems(patches))
    this.dropHidden()
  }

  /** How many items each layer holds. */
  layerCounts(): Map<string, number> {
    const counts = new Map<string, number>()
    for (const item of this.store.all()) {
      if (this.isGroup(item)) continue
      const layer = this.store.layerOf(item)
      counts.set(layer, (counts.get(layer) ?? 0) + 1)
    }
    return counts
  }

  /** The board in reading order (W5 D4); a hidden layer's items marked, for the list to show apart. */
  readingOrder(): { shown: ListNode[]; hidden: ListNode[] } {
    const onHidden = (item: BoardItem) => this.store.onHiddenLayer(item.id)
    return { shown: readingOrder(this.store, (item) => !onHidden(item)), hidden: readingOrder(this.store, onHidden) }
  }

  /** The ids of the items whose text holds the query (W5 D1), in reading order; hidden layers left out. */
  find(query: string): string[] {
    this.query = query
    return findMatches(this.store, query, (item) => !this.store.onHiddenLayer(item.id)).map((item) => item.id)
  }

  /** Outlines a find match and brings it into view, its collapsed branch opened (one undo step); null clears it. */
  showFound(id: string | null): void {
    this.found = id
    if (id && this.store.has(id)) {
      this.unfold(id)
      this.turnToMatch(id)
      this.bringIntoView(id)
    }
    this.requestRender(false)
  }

  /** A flip card whose match is only on its back turns over (W6 D4); one undo step. */
  private turnToMatch(id: string) {
    const item = this.store.get(id)!
    const q = folded(this.query.trim())
    if (item.type !== 'card' || !q || folded(plainText(item.text)).includes(q) || !folded(plainText(item.back)).includes(q)) return
    const turn = turnedTo(item, true)
    if (turn) {
      this.run(new PatchItems([patchOf(item, turn)]))
      this.animate(TURN_MS)
    }
  }

  /**
   * Edits the grid cell after a cell (W6 D3): the next one (Tab, on to the next row), the previous one (Shift+Tab), or
   * the one below (Enter). Nothing past the grid's ends.
   */
  editCell(id: string, slot: string, way: 'next' | 'previous' | 'below'): void {
    const item = this.store.get(id)
    const at = cellOf(slot)
    if (!item || !at) return
    const cells = cellsOf(item)
    const columns = cells[0]?.length ?? 0
    const index = at.row * columns + at.column + (way === 'next' ? 1 : way === 'previous' ? -1 : columns)
    if (index < 0 || index >= cells.length * columns) return
    const row = Math.floor(index / columns)
    const column = index % columns
    this.editText(id, cellKey(row, column))
  }

  /** The grid cell picked (W6), if it is still on a selected grid. */
  gridCell(): { id: string; row: number; column: number } | null {
    const cell = this.cell
    const item = cell && this.selection.size === 1 && this.selection.has(cell.id) ? this.store.get(cell.id) : undefined
    if (!item || item.type !== 'grid') return null
    const cells = cellsOf(item)
    return cell!.row < cells.length && cell!.column < (cells[0]?.length ?? 0) ? cell : null
  }

  /** Changes a grid: rows, columns, a cell's fill (W6); its height fits its rows again. One undo step. */
  setGrid(id: string, fields: Partial<BoardItem>): void {
    const item = this.store.get(id)
    if (!item || item.type !== 'grid' || this.store.isLocked(item) || !Object.keys(fields).length) return
    this.run(new PatchItems(this.fitHeights([patchOf(item, fields)])))
  }

  /** Shows an item (a list row, `?item=`): its collapsed branch opened, in view, selected. False when it is not on the board. */
  showItem(id: string, remember = false): boolean {
    const item = this.store.get(id)
    if (!item || this.store.onHiddenLayer(id)) return false
    if (remember) this.remember()
    this.unfold(id)
    this.bringIntoView(id)
    this.select([this.store.outermost(item).id === id ? id : id])
    return true
  }

  /** Follows an item's link: another item (the view kept to go back to) or a URL, through the host. */
  followLink(item: BoardItem): void {
    const link = linkOf(item)
    if (link) this.follow('item' in link ? `item:${link.item}` : link.url)
  }

  /** Back to the view before the last item link followed (W5 D2). */
  back(): void {
    const view = this.backStack.pop()
    if (!view) return
    Object.assign(this.view, view)
    this.viewChanged()
  }

  /** Sets the selected items' link (a URL, `item:{id}`, or '' to remove it); one undo step. */
  setLink(link: string): void {
    const patches = this.selected()
      .filter((item) => !itemType(item.type).ends && !this.isGroup(item) && !this.store.isLocked(item))
      .map((item) => patchOf(item, { link: link || undefined }))
    if (patches.length) this.run(new PatchItems(patches))
  }

  /** Starts "Link to item…": the next click on an item links the selection to it; Escape cancels. */
  pickLinkTarget(): void {
    const ids = this.selected().filter((item) => !itemType(item.type).ends && !this.isGroup(item)).map((item) => item.id)
    this.linking = ids.length ? ids : null
    this.updateCursor()
    this.emitState()
  }

  private linkTo(target: string) {
    const ids = this.linking ?? []
    this.linking = null
    this.selection = new Set(ids)
    this.setLink(`item:${target}`)
    this.updateCursor()
    this.emitState()
  }

  private follow(href: string) {
    if (!href.startsWith('item:')) return this.host.openLink(href)
    if (!this.showItem(href.slice(5), true)) this.host.onMissingItem()
  }

  private remember() {
    this.backStack.push({ x: this.view.x, y: this.view.y, zoom: this.view.zoom })
    if (this.backStack.length > 50) this.backStack.shift()
  }

  /** Opens the collapsed nodes above an item (W3), one undo step. */
  private unfold(id: string) {
    const closed: BoardItem[] = []
    for (let at = this.store.get(treeParentOf(this.store.get(id)!) ?? ''); at; at = this.store.get(treeParentOf(at) ?? '')) {
      if (at.collapsed === true) closed.push(at)
    }
    if (closed.length) this.run(new PatchItems(closed.map((node) => patchOf(node, { collapsed: undefined }))))
  }

  /** Centers an item, zoomed out to fit it when it is bigger than the screen. */
  private bringIntoView(id: string) {
    const box = this.store.box(id)
    if (!box) return
    const room = 0.8
    const zoom = Math.min(this.view.zoom, (this.renderer.width * room) / box.w, (this.renderer.height * room) / box.h)
    this.view.zoomAt(zoom, { x: 0, y: 0 })
    this.view.x = box.x + box.w / 2 - this.renderer.width / 2 / this.view.zoom
    this.view.y = box.y + box.h / 2 - this.renderer.height / 2 / this.view.zoom
    this.viewChanged()
  }

  /** The board's layers into the store; selected items now hidden leave the selection. */
  private applyLayers() {
    const layers = this.layers()
    this.store.setLayers(
      layers.map((layer) => layer.id),
      layers.filter((layer) => layer.hidden).map((layer) => layer.id),
      layers.filter((layer) => layer.locked).map((layer) => layer.id),
    )
    // New items never go to a hidden layer, where they would vanish.
    if (!layers.some((layer) => layer.id === this.activeLayer && !layer.hidden)) this.activeLayer = BASE_LAYER
    this.dropHidden()
  }

  private dropHidden() {
    for (const id of this.selection) if (this.store.isHidden(id)) this.selection.delete(id)
    if (this.found && this.store.isHidden(this.found)) this.found = null
  }

  /** A new item on the active layer (the base layer: no `layer`). */
  private onActiveLayer(item: BoardItem): BoardItem {
    if (this.isGroup(item)) return item
    const copy = { ...item }
    if (this.activeLayer === BASE_LAYER) delete copy.layer
    else copy.layer = this.activeLayer
    return copy
  }

  // ── Pointer ───────────────────────────────────────────────────────────────

  private onPointerDown(e: PointerEvent) {
    this.focus()
    if (e.button !== 0 && e.button !== 1) return
    const screen = this.local(e)
    const board = this.view.toBoard(screen)
    this.downAt = screen
    this.container.setPointerCapture(e.pointerId)

    if (e.button === 0 && this.linking) {
      const target = this.itemAt(board)
      if (target) this.linkTo(this.store.outermost(target).id)
      return
    }
    if (e.button === 0 && this.tool === 'select') {
      const marked = this.linkMarkAt(screen)
      if (marked) return this.followLink(marked)
    }
    if (e.button === 0 && (e.ctrlKey || e.metaKey)) {
      const href = this.linkAt(board, screen)
      if (href) return this.follow(href)
    }
    if (e.button === 1 || this.spaceDown || this.readOnly) {
      this.gesture = { kind: 'pan', last: screen }
      this.updateCursor()
      return
    }
    if (this.tool === CONNECTOR) {
      this.startConnect(board, null)
      return
    }
    if (this.tool === 'pen') {
      this.gesture = { kind: 'draw', points: [board] }
      return
    }
    if (this.tool === 'eraser') {
      const g = { kind: 'erase' as const, ids: new Set<string>(), last: board }
      this.gesture = g
      this.erase(g, board)
      return
    }
    if (this.tool !== 'select') {
      this.gesture = { kind: 'create', start: board, rect: { ...board, w: 0, h: 0 } }
      return
    }

    const pressed = this.buttonAt(screen)
    if (pressed) {
      this.run(new PatchItems([patchOf(pressed, itemType(pressed.type).button!.press(pressed))]))
      this.animate(TURN_MS)
      return
    }
    const fold = this.foldAt(screen)
    if (fold) {
      this.run(new PatchItems([patchOf(fold, { collapsed: fold.collapsed === true ? undefined : true })]))
      return
    }
    const single = this.selected()
    const end = single.length === 1 ? this.endHandleAt(single[0], screen) : null
    if (end) {
      this.gesture = { kind: 'end', side: end, original: single[0], target: null }
      return
    }
    const bend = single.length === 1 ? this.bendHandleAt(single[0], screen) : null
    if (bend) {
      this.startBend(single[0], bend)
      return
    }
    // A selected item's handles before the dots around it (they sit close, W2).
    const handle = single.length === 1 && this.hasHandles(single[0]) ? this.handleAt(single[0], screen) : null
    const anchor = handle ? null : this.anchorAt(screen)
    if (anchor) {
      this.startConnect(this.dot(anchor.item, anchor.side), { item: anchor.item.id, anchor: anchor.side })
      return
    }
    const lane = handle ? null : this.dividerAt(board)
    if (lane) {
      this.gesture = { kind: 'divider', original: lane.item, index: lane.index }
    } else if (handle === 'rotate') {
      this.gesture = { kind: 'rotate', original: single[0] }
    } else if (handle) {
      this.gesture = { kind: 'resize', handle, original: single[0] }
    } else {
      const found = this.itemAt(board)
      // A click on a group's member selects the group, unless the member itself is selected (double-click).
      const hit = found && (this.selection.has(found.id) ? found : this.store.outermost(found))
      // A click on a grid already selected picks the cell under it (W6).
      const picked = hit?.type === 'grid' && this.selection.size === 1 && this.selection.has(hit.id) ? cellAt(hit, toLocal(hit, board), this.textFit()) : null
      this.cell = picked && hit ? { id: hit.id, ...picked } : null
      if (hit) {
        if (e.shiftKey) {
          if (this.selection.has(hit.id)) this.selection.delete(hit.id)
          else this.selection.add(hit.id)
        } else if (!this.selection.has(hit.id)) {
          this.selection = new Set([hit.id])
        }
        this.startMove(board, e.altKey)
        this.emitState()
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
    this.pointer = board
    if (!g) {
      // On a dot, its item stays the hovered one (the dot sits just outside it).
      const dot = this.anchorAt(screen)
      this.setHover(dot ? dot.item : this.tool === 'select' || this.tool === CONNECTOR ? this.itemAt(board) : null)
      const quick = dot && this.tool === 'select' && this.canQuickAdd(dot.item) ? dot : null
      if (quick?.item.id !== this.hoverDot?.item.id || quick?.side !== this.hoverDot?.side) {
        this.hoverDot = quick
        this.requestRender(false)
      }
      const marked = this.tool === 'select' ? this.linkMarkAt(screen) : null
      const href = marked ? String(marked.link) : this.tool === 'select' ? this.linkAt(board) : null
      this.container.title = href?.startsWith('item:') ? this.host.text('linkToItem') : (href ?? '')
      this.updateCursor(screen, !!href)
      return
    }
    if (g.kind === 'pan') {
      this.view.panBy(screen.x - g.last.x, screen.y - g.last.y)
      g.last = screen
      this.viewChanged()
      return
    }
    if (g.kind === 'draw') {
      g.points.push(smoothed(g.points[g.points.length - 1], board))
      this.requestRender(false)
      return
    }
    if (g.kind === 'erase') {
      this.erase(g, board)
      return
    }
    const moved = this.downAt && Math.hypot(screen.x - this.downAt.x, screen.y - this.downAt.y) >= DRAG_THRESHOLD
    if (!moved) return

    switch (g.kind) {
      case 'move': {
        let dx = board.x - g.start.x
        let dy = board.y - g.start.y
        const moved = { ...g.box, x: g.box.x + dx, y: g.box.y + dy }
        this.guides = []
        // Alt turns snapping off (spec Q4).
        if (!e.altKey) {
          const snapped = snap(moved, g.others, SNAP / this.view.zoom)
          dx += snapped.dx
          dy += snapped.dy
          this.guides = snapped.guides
        }
        g.originals.forEach((o) => this.store.set({ ...o, ...translated(o, dx, dy) }))
        // The frame the selection lands in when dropped, highlighted (D3).
        const roots = g.roots.map((id) => this.store.get(id)!)
        const joining = roots.some((item) => itemType(item.type).container !== 'frame')
        // Swimlanes land only in frames; other items in a swimlane first (spec Q7 D2).
        const framesOnly = roots.every((item) => isBoxContainer(item))
        g.frame = joining
          ? this.store.frameAt(center({ ...moved, x: g.box.x + dx, y: g.box.y + dy }), new Set(g.originals.map((o) => o.id)), framesOnly)
          : null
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
      case 'bend': {
        let at = g.axis === 'x' ? { x: board.x, y: g.start.y } : g.axis === 'y' ? { x: g.start.x, y: board.y } : board
        this.guides = []
        if (!e.altKey) {
          const snapped = snap({ ...at, w: 0, h: 0 }, g.others, SNAP / this.view.zoom)
          at = { x: at.x + (g.axis === 'y' ? 0 : snapped.dx), y: at.y + (g.axis === 'x' ? 0 : snapped.dy) }
          this.guides = snapped.guides
        }
        const via = waypointsOf(g.original)
        if (g.added) via.splice(g.index, 0, at)
        else via[g.index] = at
        this.store.set({ ...g.original, waypoints: flatWaypoints(via) })
        break
      }
      case 'resize':
        // An image keeps its proportions unless Shift is held; other items the other way round (spec Q5).
        this.store.set(this.fitHeight({ ...g.original, ...resize(g.original, g.handle, board, itemType(g.original.type).keepRatio ? !e.shiftKey : e.shiftKey) }))
        break
      case 'rotate':
        this.store.set({ ...g.original, rotation: rotation(g.original, board, e.shiftKey) })
        break
      case 'marquee': {
        g.rect = rectFrom(g.start, board)
        const inside = this.store
          .inRect(g.rect)
          .filter((item) => !this.store.isLocked(item) && contains(g.rect, this.store.box(item.id)!))
          .map((item) => this.store.outermost(item).id)
        this.selection = new Set([...g.before, ...inside])
        this.emitState()
        break
      }
      case 'create':
        g.rect = rectFrom(g.start, board)
        break
      case 'divider':
        this.store.set(this.fitHeight({ ...g.original, ...itemType(g.original.type).divider!.move(g.original, g.index, toLocal(g.original, board)) }))
        break
    }
    this.requestRender(false)
    if (g.kind === 'move' || g.kind === 'resize' || g.kind === 'rotate' || g.kind === 'end' || g.kind === 'bend') this.emitState()
  }

  private onPointerUp(e: PointerEvent) {
    const g = this.gesture
    this.gesture = null
    if (this.container.hasPointerCapture(e.pointerId)) this.container.releasePointerCapture(e.pointerId)
    if (!g) return
    const screen = this.local(e)
    const moved = !!this.downAt && Math.hypot(screen.x - this.downAt.x, screen.y - this.downAt.y) >= DRAG_THRESHOLD

    this.guides = []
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
        const added = g.kind === 'move' ? g.added : null
        if (moved && (patches.length || added)) {
          const commands: Command[] = added ? [new AddItems(added)] : []
          if (patches.length) commands.push(new PatchItems(patches))
          if (g.kind === 'move') this.commit(commands, g.roots, new Set(g.originals.map((o) => o.id)), this.dropInTree(g.roots, g.originals))
          else this.commit(commands, [], new Set(), g.kind === 'resize' ? this.leaving(g.original.id) : [])
        } else if (added) {
          // An Alt-click without a drag copies nothing.
          new AddItems(added).revert(this.store)
          this.select([])
        } else if (g.kind === 'move' && !e.shiftKey) {
          // A click on one item of a selection selects just that one.
          const found = this.itemAt(this.view.toBoard(screen))
          if (found) this.select([this.selection.has(found.id) ? found.id : this.store.outermost(found).id])
        }
        break
      }
      case 'create':
        this.create(moved ? g.rect : null, g.start)
        break
      case 'connect':
        if (moved) this.createConnector(g.from, g.to)
        // A click on a dot of the select tool: a connected copy on that side (W2 D1).
        else if (this.tool === 'select' && 'item' in g.from && g.from.anchor && g.from.anchor !== 'auto') this.quickAdd(g.from.item, g.from.anchor)
        break
      case 'end': {
        const now = this.store.get(g.original.id)!
        if (JSON.stringify(now[g.side]) !== JSON.stringify(g.original[g.side])) {
          this.history.record(new PatchItems([patchOf(g.original, { [g.side]: now[g.side] })]))
          this.changed(true)
        }
        break
      }
      case 'bend': {
        const now = this.store.get(g.original.id)!
        if (moved && JSON.stringify(now.waypoints) !== JSON.stringify(g.original.waypoints)) {
          this.history.record(new PatchItems([patchOf(g.original, { waypoints: now.waypoints })]))
          this.changed(true)
        } else this.store.set(g.original)
        break
      }
      case 'divider': {
        const now = this.store.get(g.original.id)!
        const fields = [...Object.keys(itemType(now.type).divider!.move(g.original, g.index, { x: 0, y: 0 })), 'h']
        if (fields.some((key) => JSON.stringify(now[key]) !== JSON.stringify(g.original[key]))) {
          this.history.record(new PatchItems([{ id: now.id, before: pick(g.original, fields), after: pick(now, fields) }]))
          this.changed(true)
        }
        break
      }
      case 'draw':
        this.addStroke(g.points)
        break
      case 'erase':
        if (g.ids.size) {
          this.selection = g.ids
          this.deleteSelection()
        }
        break
      case 'marquee':
        break
    }
    this.updateCursor(screen)
    this.requestRender(true)
    this.emitState()
  }

  private onDoubleClick(e: MouseEvent) {
    if (this.tool !== 'select' || this.readOnly) return
    // On a bend of the selected connector: take it out (W2).
    const [only] = this.selection.size === 1 ? this.selected() : []
    const bend = only ? this.bendHandleAt(only, this.local(e)) : null
    if (bend?.waypoint != null) {
      const via = waypointsOf(only)
      via.splice(bend.waypoint, 1)
      this.run(new PatchItems([patchOf(only, { waypoints: flatWaypoints(via) })]))
      return
    }
    const hit = this.itemAt(this.view.toBoard(this.local(e)))
    if (!hit) return
    if (this.store.isLocked(hit)) return this.select([hit.id])
    const board = this.view.toBoard(this.local(e))
    if (itemType(hit.type).container === 'frame') {
      this.select([hit.id])
      this.host.onEditTitle(hit)
    } else if (itemType(hit.type).container === 'pool') {
      // A swimlane's title, or a lane's, under the pointer.
      this.select([hit.id])
      const title = titleAt(hit, toLocal(hit, board))
      if (title !== null) this.host.onEditTitle(hit, title < 0 ? undefined : title)
    } else if (!this.selection.has(hit.id) && this.store.outermost(hit) !== hit) {
      // Into a group: the member itself.
      this.select([hit.id])
    } else if (itemType(hit.type).textBox(hit) || itemType(hit.type).sections) this.editText(hit.id, this.slotAt(hit, board))
  }

  // ── Clipboard ─────────────────────────────────────────────────────────────

  private onCopy(e: ClipboardEvent, cut: boolean) {
    if (!this.selection.size || !e.clipboardData) return
    const items = copyOf([...this.selection], this.store)
    e.clipboardData.setData(CLIPBOARD_TYPE, serialize(items))
    e.clipboardData.setData('text/plain', textOf(items))
    e.preventDefault()
    if (cut && !this.readOnly) this.deleteSelection()
  }

  private onPaste(e: ClipboardEvent) {
    if (!e.clipboardData || this.readOnly) return
    e.preventDefault()
    // Image files first: a screenshot or a file copied elsewhere (spec Q5).
    const files = imageFiles(e.clipboardData.files)
    if (files.length) return this.uploadImages(files)
    const items = deserialize(e.clipboardData.getData(CLIPBOARD_TYPE))
    if (items?.length) return this.paste(items, true)
    // Text from elsewhere becomes a sticky note (D5).
    const text = e.clipboardData.getData('text/plain')
    if (!text.trim()) return
    const definition = itemType('sticky')
    const { w, h } = definition.defaultSize
    const at = this.pointer ?? this.view.toBoard({ x: this.renderer.width / 2, y: this.renderer.height / 2 })
    const item: BoardItem = { id: newId(), type: 'sticky', x: at.x - w / 2, y: at.y - h / 2, w, h, rotation: 0, z: this.store.topZ() + 1, ...definition.create({}), text: richText(text) }
    this.addItems([item])
  }

  /** Pastes copied items: at the pointer when it is over the board, else 20 units right and down; selected. */
  private paste(items: BoardItem[], atPointer: boolean) {
    const box = union(items.filter((item) => !isPlaced(item.type)).map((item) => item as Rect))
    let dx = PASTE_OFFSET
    let dy = PASTE_OFFSET
    if (atPointer && this.pointer && box) {
      dx = this.pointer.x - (box.x + box.w / 2)
      dy = this.pointer.y - (box.y + box.h / 2)
    }
    const added = pasted(items, dx, dy, this.store.topZ())
    const ids = new Set(added.map((item) => item.id))
    const roots = added.filter((item) => !ids.has(parentOf(item) ?? ''))
    this.addItems(added, roots.map((item) => item.id))
    this.select(roots.map((item) => item.id))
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
    // Read-only: select all (to copy), find and Back; nothing that changes the board.
    if (this.readOnly && !(mod && (key.toLowerCase() === 'a' || key.toLowerCase() === 'f')) && !(e.altKey && key === 'ArrowLeft')) return
    if (mod && e.altKey && (e.code === 'KeyC' || e.code === 'KeyV')) {
      if (e.code === 'KeyC') this.copyStyle()
      else this.pasteStyle()
    } else if (mod && e.shiftKey && e.code === 'KeyL') {
      this.toggleLock()
    } else if (mod && key.toLowerCase() === 'z') {
      if (e.shiftKey) this.redo()
      else this.undo()
    } else if (mod && key.toLowerCase() === 'y') {
      this.redo()
    } else if (mod && key.toLowerCase() === 'a') {
      this.select([...new Set(this.store.visible().map((item) => this.store.outermost(item).id))])
    } else if (mod && key.toLowerCase() === 'd') {
      this.duplicate()
    } else if (mod && key.toLowerCase() === 'g') {
      if (e.shiftKey) this.ungroup()
      else this.group()
    } else if (mod && (e.code === 'BracketRight' || e.code === 'BracketLeft' || key === ']' || key === '[' || key === '}' || key === '{')) {
      const up = e.code === 'BracketRight' || key === ']' || key === '}'
      if (!e.shiftKey) this.orderStep(up)
      else if (up) this.bringToFront()
      else this.sendToBack()
    } else if (key === 'Delete' || key === 'Backspace') {
      this.deleteSelection()
    } else if (e.altKey && key === 'ArrowLeft') {
      this.back()
    } else if (mod && key.toLowerCase() === 'f') {
      this.host.onFind()
    } else if (key === 'Escape' && this.linking) {
      this.linking = null
      this.updateCursor()
      this.emitState()
    } else if (key === 'Escape') {
      if (this.tool !== 'select') this.setTool('select')
      else this.select([])
    } else if (key === 'Tab' && !mod) {
      e.preventDefault()
      const [only, ...rest] = this.selected()
      if (only && !rest.length) this.addTreeNode(only.id, 'child')
    } else if (key === 'Enter') {
      const [only] = this.selected()
      if (only && !this.store.isLocked(only) && itemType(only.type).textBox(only)) this.editText(only.id)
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
    } else if (!mod && key === '?') {
      this.host.onShortcuts()
    } else if (!mod && !e.altKey && toolShortcut(key)) {
      const shortcut = toolShortcut(key)!
      this.setTool(shortcut.tool!, shortcut.shape)
    } else {
      return
    }
    e.preventDefault()
  }

  private nudge(key: string, step: number) {
    const dx = key === 'ArrowLeft' ? -step : key === 'ArrowRight' ? step : 0
    const dy = key === 'ArrowUp' ? -step : key === 'ArrowDown' ? step : 0
    const patches = this.moving(this.unlocked([...this.selection])).map((item) => patchOf(item, translated(item, dx, dy))).filter((p) => Object.keys(p.after).length)
    if (patches.length) this.run(new PatchItems(patches))
  }

  // ── Helpers ───────────────────────────────────────────────────────────────

  private create(rect: Rect | null, at: Point) {
    const definition = itemType(this.tool)
    const size = rect && rect.w >= MIN_SIZE && rect.h >= MIN_SIZE ? rect : null
    // A library shape has a size of its own (spec Q7); a frame a preset's, when one is picked (W1).
    const base =
      (definition.type === 'shape' && shapeOf(this.shape)?.defaultSize) ||
      (definition.container === 'frame' && this.framePreset) ||
      definition.defaultSize
    const w = size?.w ?? base.w
    const h = size?.h ?? base.h
    const item: BoardItem = {
      id: newId(),
      type: this.tool,
      x: size?.x ?? at.x - w / 2,
      y: size?.y ?? at.y - h / 2,
      w,
      h,
      rotation: 0,
      z: this.store.topZ() + 1,
      ...definition.create({ shape: this.shape, icon: this.icon }),
    }
    if (definition.autoHeight) item.h = this.fitHeight(item).h
    const createdTool = this.tool
    if (definition.container === 'frame') {
      item.title = `Frame ${this.store.all().filter((i) => itemType(i.type).container === 'frame').length + 1}`
      this.addItems([item], [], this.inside(item))
    } else if (definition.container === 'pool') {
      // A swimlane takes in what it is drawn over, and joins the frame it lands in.
      this.addItems([item], [item.id], this.inside(item))
    } else this.addItems([item])
    this.tool = 'select'
    this.select([item.id])
    // A new item opens for typing: its text, or its first part (a grid's title, a code block's code, W6).
    if (createdTool === 'sticky' || createdTool === 'card' || definition.autoHeight)
      this.editText(item.id, definition.textBox(item) ? MAIN_SLOT : (definition.sections?.(item, this.textFit())[0]?.key ?? MAIN_SLOT))
  }

  /** An image item for an uploaded image, centered on `at`, at its own size fit within 800 units. */
  private imageItem(image: UploadedImage, at: Point): BoardItem {
    const scale = Math.min(1, IMAGE_FIT / Math.max(image.width, image.height, 1))
    const w = Math.max(1, Math.round(image.width * scale))
    const h = Math.max(1, Math.round(image.height * scale))
    return { id: newId(), type: 'image', x: at.x - w / 2, y: at.y - h / 2, w, h, rotation: 0, z: this.store.topZ() + 1, image: image.id, name: image.name }
  }

  /** The stroke the pen tool drew, simplified, as one item; the pen stays picked. */
  private addStroke(points: Point[]) {
    const item = penItem(
      { id: newId(), type: 'pen', rotation: 0, z: this.store.topZ() + 1, style: { ...this.pen } },
      simplified(points, 0.75 / this.view.zoom),
    )
    this.addItems([item])
  }

  /** The pen strokes along the pointer's path since the last move: hidden now, removed when it lifts (D4). */
  private erase(g: { ids: Set<string>; last: Point }, to: Point) {
    const step = 4 / this.view.zoom
    const steps = Math.max(1, Math.ceil(Math.hypot(to.x - g.last.x, to.y - g.last.y) / step))
    const before = g.ids.size
    for (let i = 1; i <= steps; i++) {
      const p = { x: g.last.x + ((to.x - g.last.x) * i) / steps, y: g.last.y + ((to.y - g.last.y) * i) / steps }
      const hit = this.itemAt(p, (item) => item.type === 'pen' && !this.store.isLocked(item) && !g.ids.has(item.id))
      if (hit) g.ids.add(hit.id)
    }
    g.last = to
    if (g.ids.size !== before) this.requestRender(true)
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
    const item = this.onActiveLayer({ ...this.draftConnector(from, to), id: newId() })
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
    if (g) return null
    // The select tool shows the dots of a single selected item too, for quick add (W2).
    const [only] = this.tool === 'select' && !this.hover && this.selection.size === 1 ? this.selected() : []
    const item = this.hover ?? (only && this.canQuickAdd(only) ? only : null)
    if (!item || !itemType(item.type).connectable) return null
    return this.tool === 'select' || this.tool === CONNECTOR ? item : null
  }

  /** Tree nodes (W3): sticky notes, shapes and text, not locked. */
  private canBranch(item: BoardItem): boolean {
    return canBeNode(item) && !this.store.isLocked(item)
  }

  /** A new node under `parent` (W3), right after `after` or last, not yet on the board. */
  private treeNode(parent: BoardItem, after: BoardItem | null, root: BoardItem): BoardItem {
    const kids = this.store.childrenOf(parent.id)
    const node: BoardItem = { ...savedItem(parent), id: newId(), z: this.store.topZ() + 1, [textKeyOf(parent)]: [], treeParent: parent.id }
    for (const key of ['treeLayout', 'collapsed', 'sections', 'locked']) delete node[key]
    const frame = parentOf(parent)
    if (!frame || !isBoxContainer(this.store.get(frame)!)) delete node.parent
    const style: Record<string, unknown> = { ...(node.style as Record<string, unknown> | undefined) }
    const next = typeof parent.shape === 'string' ? shapeOf(parent.shape)?.child : undefined
    const shape = next && shapeOf(next)
    if (shape) {
      Object.assign(node, { shape: shape.name, ...(shape.defaultSize ?? { w: 160, h: 100 }) })
      style.fill = shape.style?.fill ?? 'white'
      style.stroke = shape.style?.stroke ?? 'gray'
    }
    // A branch keeps its color below the root's children; each child of a mind map's root gets the next one (D4).
    const parentStroke = (parent.style as Record<string, unknown> | undefined)?.stroke
    if (node.type === 'shape' && treeParentOf(parent) && parentStroke) style.stroke = parentStroke
    else if (node.type === 'shape' && !treeParentOf(parent) && layoutOf(root) !== 'down') style.stroke = BRANCH_COLORS[kids.length % BRANCH_COLORS.length]
    node.style = style
    return { ...node, ...newNodePlace(parent, after, kids, root, node) }
  }

  /**
   * A tree node dropped (W3): on another tree's node (not its own subtree) it becomes that node's last child; a node
   * dragged far from its tree (two levels' room) leaves it, a root of its own. Elsewhere the layout reorders it (D3).
   */
  private dropInTree(roots: string[], originals: BoardItem[]): ItemPatch[] {
    const node = roots.length === 1 ? this.store.get(roots[0]) : undefined
    const inTree = (item: BoardItem) => canBeNode(item) && (!!treeParentOf(item) || this.store.childrenOf(item.id).length > 0)
    if (!node || !inTree(node)) return []
    const moving = new Set(originals.map((o) => o.id))
    const get = (id: string) => this.store.get(id)
    const target = this.itemAt(center(this.store.box(node.id)!), (other) => !moving.has(other.id) && inTree(other))
    if (target) {
      const kids = this.store.childrenOf(target.id).filter((kid) => kid.id !== node.id)
      return [patchOf(node, { treeParent: target.id, treeLayout: undefined, ...newNodePlace(target, null, kids, rootOf(target, get), node) })]
    }
    if (!treeParentOf(node)) return []
    const root = rootOf(node, get)
    const rest = union([root.id, ...this.store.subtree([root.id])].filter((id) => !moving.has(id)).map((id) => this.store.box(id)!))!
    const reach = 2 * LEVEL_ACROSS
    const near = { x: rest.x - reach, y: rest.y - reach, w: rest.w + reach * 2, h: rest.h + reach * 2 }
    return intersects(near, this.store.box(node.id)!) ? [] : [patchOf(node, { treeParent: undefined, treeLayout: layoutOf(root) })]
  }

  /** The collapse circle under a screen point (W3): a collapsed node's, or the "−" of the hovered or selected node. */
  private foldAt(screen: Point): BoardItem | null {
    if (this.tool !== 'select') return null
    const p = this.view.toBoard(screen)
    const reach = (FOLD_OFFSET + FOLD_RADIUS) / this.view.zoom
    for (const item of this.store.inRect({ x: p.x - reach, y: p.y - reach, w: reach * 2, h: reach * 2 })) {
      if (!this.foldable(item)) continue
      const at = this.view.toScreen(foldPoint(item, this.store, this.view.zoom))
      if (Math.hypot(at.x - screen.x, at.y - screen.y) <= FOLD_RADIUS + 2) return item
    }
    return null
  }

  /** A node showing its collapse circle: collapsed, or with children and hovered or selected. */
  private foldable(item: BoardItem): boolean {
    if (!this.store.childrenOf(item.id).length || this.store.isLocked(item)) return false
    return item.collapsed === true || item.id === this.hover?.id || (this.selection.size === 1 && this.selection.has(item.id))
  }

  /** Quick add (W2 D1) is for sticky notes, shapes and text: not locked items, containers or images. */
  private canQuickAdd(item: BoardItem): boolean {
    const definition = itemType(item.type)
    return !!definition.connectable && !definition.container && !definition.keepRatio && !this.store.isLocked(item)
  }

  /**
   * A copy of an item (no text) on one side of it, past the items in the way, and a connector between the two:
   * not yet on the board.
   */
  private quickAddItems(source: BoardItem, side: Side): [BoardItem, BoardItem] {
    const dir = sidePort(source, side).dir!
    const step = (side === 'left' || side === 'right' ? source.w : source.h) + QUICK_GAP
    let box = { x: source.x, y: source.y, w: source.w, h: source.h }
    for (let i = 1; i <= QUICK_TRIES; i++) {
      box = { ...box, x: source.x + dir.x * step * i, y: source.y + dir.y * step * i }
      const inside = { x: box.x + 1, y: box.y + 1, w: box.w - 2, h: box.h - 2 }
      const blocked = this.store
        .inRect(inside)
        .some((other) => !this.isGroup(other) && !itemType(other.type).ends && !isBoxContainer(other))
      if (!blocked) break
    }
    const z = this.store.topZ()
    const copy: BoardItem = { ...savedItem(source), id: newId(), x: box.x, y: box.y, z: z + 1, [textKeyOf(source)]: [] }
    delete copy.sections
    const parent = parentOf(source)
    if (!parent || !isBoxContainer(this.store.get(parent)!)) delete copy.parent
    const definition = itemType(CONNECTOR)
    const connector = definition.place!(
      {
        id: newId(), type: CONNECTOR, x: 0, y: 0, w: 1, h: 1, rotation: 0, z: z + 2, ...definition.create({}),
        from: { item: source.id, anchor: side }, to: { item: copy.id, anchor: OPPOSITE[side] },
      },
      (id) => (id === copy.id ? copy : this.store.get(id)),
    )
    return [copy, connector]
  }

  /** Puts a connected copy on one side of an item, selected and in text editing (W2 D1); one undo step. */
  private quickAdd(id: string, side: Side) {
    const source = this.store.get(id)
    if (!source || !this.canQuickAdd(source)) return
    const [copy, connector] = this.quickAddItems(source, side)
    this.hoverDot = null
    this.run(new AddItems([copy, connector]))
    this.editText(copy.id)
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

  /** The bend handles of a connector (W2): none for a locked one or anything else. */
  private bendHandles(item: BoardItem): BendHandle[] {
    const line = itemType(item.type).ends && !this.store.isLocked(item) ? placementOf(item)?.route.line : null
    return line ? bendHandles(line, (item.routing as Routing | undefined) ?? 'straight', waypointsOf(item)) : []
  }

  /** The bend handle of a selected connector under a screen point: a waypoint first, else the middle of a stretch. */
  private bendHandleAt(item: BoardItem, screen: Point): BendHandle | null {
    let best: BendHandle | null = null
    let bestDistance = HANDLE_SIZE
    for (const handle of this.bendHandles(item)) {
      const at = this.view.toScreen(handle.at)
      const d = Math.hypot(at.x - screen.x, at.y - screen.y) - (handle.waypoint != null ? 2 : 0)
      if (d <= bestDistance) [best, bestDistance] = [handle, d]
    }
    return best
  }

  private startBend(item: BoardItem, handle: BendHandle) {
    const added = handle.waypoint == null
    const index = handle.waypoint ?? waypointIndex(placementOf(item)!.route.line, waypointsOf(item), handle.at)
    const others = this.store
      .inRect(this.view.visible(this.renderer.width, this.renderer.height))
      .filter((other) => !this.isGroup(other) && !itemType(other.type).ends)
      .map((other) => this.store.box(other.id)!)
    this.gesture = { kind: 'bend', original: item, index, axis: handle.axis, start: handle.at, others, added }
  }

  /** The end handle of a selected connector under a screen point. */
  private endHandleAt(item: BoardItem, screen: Point): 'from' | 'to' | null {
    const ends = !this.store.isLocked(item) && itemType(item.type).ends?.(item)
    if (!ends) return null
    const near = (p: Point) => {
      const s = this.view.toScreen(p)
      return Math.hypot(s.x - screen.x, s.y - screen.y) <= HANDLE_SIZE
    }
    return near(ends[0]) ? 'from' : near(ends[1]) ? 'to' : null
  }

  private editText(id: string, slot = MAIN_SLOT) {
    const item = this.store.get(id)
    if (!item) return
    // Editing a cell picks it, for the row and column actions after (W6).
    const cell = item.type === 'grid' ? cellOf(slot) : null
    if (cell) this.cell = { id, ...cell }
    this.select([id])
    this.host.onEditText(item, slot)
  }

  /** The text slot of an item under a board point: the section there, or its main text. */
  private slotAt(item: BoardItem, p: Point): string {
    const local = toLocal(item, p)
    const definition = itemType(item.type)
    const sections = definition.sections?.(item, this.textFit()) ?? []
    const away = ({ box }: (typeof sections)[number]) =>
      Math.hypot(Math.max(box.x - local.x, 0, local.x - box.x - box.w), Math.max(box.y - local.y, 0, local.y - box.y - box.h))
    const hit = sections.find((s) => away(s) === 0)
    // A type with no main text (a grid's cell padding, W6): the nearest section.
    if (!hit && sections.length && !definition.textBox(item)) return sections.reduce((a, b) => (away(b) < away(a) ? b : a)).key
    return hit?.key ?? MAIN_SLOT
  }

  /** The line a drag moves under a board point, if any: between two lanes of a swimlane, two columns of a grid (W6). */
  private dividerAt(p: Point): { item: BoardItem; index: number } | null {
    const found = this.store.inRect({ x: p.x, y: p.y, w: 0, h: 0 })
    for (let i = found.length - 1; i >= 0; i--) {
      const item = found[i]
      const divider = itemType(item.type).divider
      if (!divider || this.store.isLocked(item)) continue
      const index = divider.at(item, toLocal(item, p), ANCHOR_HIT / this.view.zoom)
      if (index !== null) return { item, index }
    }
    return null
  }

  /** The item whose button (a flip card's, W6) is under a screen point. */
  private buttonAt(screen: Point): BoardItem | null {
    const board = this.view.toBoard(screen)
    const found = this.store.inRect({ x: board.x, y: board.y, w: 0, h: 0 })
    for (let i = found.length - 1; i >= 0; i--) {
      const item = found[i]
      if (itemType(item.type).button?.at(item, toLocal(item, board), this.view.zoom) && !this.store.isLocked(item)) return item
    }
    return null
  }

  /** Starts moving the selection: what it holds too, and the boxes in view to snap to. Alt moves a copy (spec Q4). */
  private startMove(start: Point, copy: boolean) {
    let added: BoardItem[] | null = null
    if (copy && this.selection.size) {
      added = pasted(copyOf([...this.selection], this.store), 0, 0, this.store.topZ())
      new AddItems(added).apply(this.store)
      const ids = new Set(added.map((item) => item.id))
      this.selection = new Set(added.filter((item) => !ids.has(parentOf(item) ?? '')).map((item) => item.id))
    }
    const roots = this.unlocked([...this.selection])
    const originals = this.moving(roots).filter((item) => !this.store.isLocked(item))
    if (!originals.length) return
    // A bent connector whose two ends move moves its bends too (W2 D2).
    const ids = new Set(originals.map((o) => o.id))
    for (const id of this.store.hangingOn(ids)) {
      const connector = this.store.get(id)!
      const ends = itemType(connector.type).attachedTo?.(connector) ?? []
      if (!ids.has(id) && !this.store.isLocked(connector) && connector.waypoints && ends.length === 2 && ends.every((end) => ids.has(end))) originals.push(connector)
    }
    const moving = new Set([...originals.map((o) => o.id), ...this.store.hangingOn(originals.map((o) => o.id))])
    const box = union(roots.map((id) => this.store.box(id)!))!
    const others = this.store
      .inRect(this.view.visible(this.renderer.width, this.renderer.height))
      .filter((item) => !moving.has(item.id) && !this.isGroup(item) && !itemType(item.type).ends)
      .map((item) => this.store.box(item.id)!)
    this.gesture = { kind: 'move', start, originals, roots, box, others, frame: null, added }
  }

  /** The ids and what they hold, at any depth, without groups (they follow their members). */
  private moving(ids: string[]): BoardItem[] {
    const held = [...ids, ...this.store.descendants(ids)]
    // A tree node carries its subtree (W3).
    return [...new Set([...held, ...this.store.subtree(held)])]
      .map((id) => this.store.get(id)!)
      .filter((item) => item && !this.isGroup(item))
  }

  /** The selection and everything it holds, groups included: what orders as one block. */
  private block(): BoardItem[] {
    const ids = this.unlocked([...this.selection])
    return [...new Set([...ids, ...this.store.descendants(ids)])].map((id) => this.store.get(id)!).filter(Boolean)
  }

  /** The boxes of the selected items that line up (connectors follow their ends). */
  private rootBoxes(): Map<string, Rect> {
    return new Map(this.selected().filter((item) => !itemType(item.type).ends && !this.store.isLocked(item)).map((item) => [item.id, this.store.box(item.id)!]))
  }

  /** Moves each selected item, with what it holds, by its own shift; one undo step. */
  private shiftRoots(moves: Map<string, Shift>) {
    const patches: ItemPatch[] = []
    for (const [id, { dx, dy }] of moves) {
      if (dx || dy) for (const item of this.moving([id])) patches.push(patchOf(item, translated(item, dx, dy)))
    }
    const real = patches.filter((p) => Object.keys(p.after).length)
    if (real.length) this.run(new PatchItems(real))
  }

  /** Adds items as one undo step, those among `roots` whose center lands in a frame joining it (D3). */
  private addItems(items: BoardItem[], roots = items.map((item) => item.id), extra: ItemPatch[] = []) {
    const add = new AddItems(items.map((item) => this.onActiveLayer(item)))
    add.apply(this.store)
    this.commit([add], roots, new Set(), extra)
  }

  /**
   * Records commands already applied, with the frame joins and leaves they cause for these ids (D3): an item whose
   * center is in a frame joins it, one outside every frame leaves its own. `skip` are frames that cannot take them.
   */
  private commit(commands: Command[], ids: string[], skip: Set<string>, extra: ItemPatch[] = []) {
    const patches = [...this.joins(ids, skip), ...extra]
    if (patches.length) {
      const join = new PatchItems(patches)
      join.apply(this.store)
      commands.push(join)
    }
    if (!commands.length) return
    this.history.record(commands.length === 1 ? commands[0] : new Batch(commands))
    this.changed(true)
  }

  private joins(ids: string[], skip: Set<string>): ItemPatch[] {
    const patches: ItemPatch[] = []
    for (const id of ids) {
      const item = this.store.get(id)
      if (!item || itemType(item.type).container === 'frame' || itemType(item.type).ends) continue
      const parent = this.store.get(parentOf(item) ?? '')
      if (parent && this.isGroup(parent)) continue
      const frame = this.store.frameAt(center(this.store.box(id)!), skip, itemType(item.type).container === 'pool')
      if (frame?.id !== parentOf(item)) patches.push(patchOf(item, { parent: frame?.id }))
    }
    return patches
  }

  /**
   * The items a new frame takes in: free items (not frames, connectors or group members) whose center is in it,
   * swimlanes too. A new swimlane takes in the items that are free or in a frame.
   */
  private inside(frame: BoardItem): ItemPatch[] {
    const pool = itemType(frame.type).container === 'pool'
    return this.store
      .inRect(frame)
      .filter((item) => item.id !== frame.id && !itemType(item.type).ends && !this.isGroup(item))
      .filter((item) => {
        const container = itemType(item.type).container
        const parent = this.store.get(parentOf(item) ?? '')
        if (pool) return !container && (!parent || itemType(parent.type).container === 'frame')
        return !parent && (!container || container === 'pool')
      })
      .filter((item) => contains(frame, { ...center(this.store.box(item.id)!), w: 0, h: 0 }))
      .map((item) => patchOf(item, { parent: frame.id }))
  }

  /** A resized frame's members whose center is now outside it: they leave it (spec Q4). */
  private leaving(id: string): ItemPatch[] {
    const frame = this.store.get(id)
    if (!frame || !isBoxContainer(frame)) return []
    return this.store
      .membersOf(id)
      .map((m) => this.store.get(m)!)
      .filter((item) => !contains(frame, { ...center(this.store.box(item.id)!), w: 0, h: 0 }))
      .map((item) => patchOf(item, { parent: undefined }))
  }

  private isGroup(item: BoardItem): boolean {
    return itemType(item.type).container === 'group'
  }

  /** Resize handles: not for connectors (end handles) nor groups. */
  private hasHandles(item: BoardItem): boolean {
    return !itemType(item.type).ends && !this.isGroup(item) && !this.store.isLocked(item)
  }

  /** The ids that can change: not locked (W1 D2). */
  private unlocked(ids: string[]): string[] {
    return ids.filter((id) => !this.store.isLocked(this.store.get(id) ?? ({} as BoardItem)))
  }

  /** The item with its height following its text, when its type wants that (W1 D1). */
  private fitHeight(item: BoardItem): BoardItem {
    const definition = itemType(item.type)
    if (!definition.autoHeight) return item
    const h = definition.fitHeight ? definition.fitHeight(item, this.textFit()) : textHeight(item, this.renderer.layout, this.renderer.measure, this.host.fontFamily)
    return h === item.h ? item : { ...item, h }
  }

  /** What laying text out needs (W6: a grid's rows). */
  private textFit(): TextFit {
    return { layout: this.renderer.layout, measure: this.renderer.measure, family: this.host.fontFamily }
  }

  /** The patches with the heights their text items now need. */
  private fitHeights(patches: ItemPatch[]): ItemPatch[] {
    return patches.map((p) => {
      const item = this.store.get(p.id)
      if (!item || !itemType(item.type).autoHeight) return p
      const h = this.fitHeight({ ...item, ...p.after } as BoardItem).h
      return h === item.h ? p : { ...p, before: { ...p.before, h: item.h }, after: { ...p.after, h } }
    })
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

  private setBoard(fields: Partial<BoardSettings>) {
    const board: Record<string, unknown> = { ...this.boardSettings(), ...fields }
    for (const key of Object.keys(board)) if (board[key] === undefined) delete board[key]
    if (Object.keys(board).length) this.extras.board = board
    else delete this.extras.board
    this.renderer.background = this.boardSettings().background ?? null
    this.renderer.lineJumps = !!this.boardSettings().lineJumps
    this.applyLayers()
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

  /** The topmost item under a board point, with a few screen pixels of tolerance. */
  private itemAt(p: Point, accept?: (item: BoardItem) => boolean): BoardItem | null {
    const tolerance = 4 / this.view.zoom
    const near = this.store.inRect({ x: p.x - tolerance, y: p.y - tolerance, w: tolerance * 2, h: tolerance * 2 })
    for (let i = near.length - 1; i >= 0; i--) {
      const item = near[i]
      if (accept && !accept(item)) continue
      if (itemType(item.type).hitTest(item, toLocal(item, p), tolerance)) return item
    }
    // A frame's title sits above its box: look a title's height down for one.
    const titles = this.store.inRect({ x: p.x, y: p.y, w: 0, h: titleRect({ x: 0, y: 0, w: 0, h: 0 } as BoardItem, this.view.zoom).h })
    for (let i = titles.length - 1; i >= 0; i--) {
      const item = titles[i]
      if (itemType(item.type).container !== 'frame' || (accept && !accept(item))) continue
      const r = titleRect(item, this.view.zoom)
      if (p.x >= r.x && p.x <= r.x + r.w && p.y >= r.y && p.y <= r.y + r.h) return item
    }
    return null
  }

  /**
   * The safe link (http, https, mailto) under a board point, in the topmost item's text; with `screen` (a Ctrl+click,
   * present mode), else the item's own link (W5 D2), which may be `item:{id}`.
   */
  private linkAt(p: Point, screen?: Point): string | null {
    const item = this.itemAt(p)
    if (!item) return null
    const box = itemType(item.type).textBox(item)
    if (box && item.id !== this.renderer.editing?.id) {
      const href = linkAt(item, box, toLocal(item, p), this.renderer.layout, this.renderer.measure, this.host.fontFamily)
      if (href && /^(https?:|mailto:)/i.test(href)) return href
    }
    const own = screen ? linkOf(this.store.outermost(item)) ?? linkOf(item) : null
    return own ? ('item' in own ? `item:${own.item}` : own.url) : null
  }

  /** The item whose link mark is under a screen point (W5 D2), topmost first. */
  private linkMarkAt(screen: Point): BoardItem | null {
    const p = this.view.toBoard(screen)
    const reach = (LINK_RADIUS * 3) / this.view.zoom
    const near = this.store.inRect({ x: p.x - reach, y: p.y - reach, w: reach * 2, h: reach * 2 })
    for (let i = near.length - 1; i >= 0; i--) {
      const at = linkMarkAt(near[i], this.view)
      if (at && Math.hypot(at.x - screen.x, at.y - screen.y) <= LINK_RADIUS + 2) return near[i]
    }
    return null
  }

  private handleAt(item: BoardItem, screen: Point): Handle | null {
    const points = this.renderer.handlePoints(this.view, item)
    for (const [name, p] of Object.entries(points) as [Handle, Point][]) {
      if (name === 'rotate' && itemType(item.type).fixedRotation) continue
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
    else if (this.readOnly) cursor = overLink ? 'pointer' : 'grab'
    else if (this.tool !== 'select' || this.linking) cursor = 'crosshair'
    else if (screen) {
      const [only] = this.selection.size === 1 ? this.selected() : []
      const handle = only && this.hasHandles(only) ? this.handleAt(only, screen) : null
      const lane = handle ? null : this.dividerAt(this.view.toBoard(screen))
      if (handle) cursor = CURSORS[handle]
      else if (lane) cursor = itemType(lane.item.type).divider!.cursor(lane.item)
      else if (this.buttonAt(screen)) cursor = 'pointer'
      else if (this.anchorAt(screen) || (only && this.endHandleAt(only, screen))) cursor = 'crosshair'
      else if (only && this.bendHandleAt(only, screen)) cursor = 'move'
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

  /** Draws the scene every frame for a while (a flip card turning, W6). */
  private animate(ms: number) {
    const end = performance.now() + ms
    const step = () => {
      this.requestRender(true)
      if (performance.now() < end) requestAnimationFrame(step)
    }
    step()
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
    const moved = !!g && (g.kind === 'move' || g.kind === 'resize' || g.kind === 'rotate' || g.kind === 'end' || g.kind === 'bend')
    const ids = !moved ? [] : g.kind === 'move' ? g.originals.map((o) => o.id) : [g.original.id]
    // What hangs on the dragged items moves with them, on the top layer too.
    const live = [...ids, ...this.store.hangingOn(ids).filter((id) => !ids.includes(id))]
      .map((id) => this.store.get(id)!)
      .filter(Boolean)
      .sort(byOrder)
    if (this.sceneDirty || moved) {
      // While dragging, the scene leaves the dragged items out once and the top layer draws them every frame.
      const hidden = new Set([...live.map((item) => item.id), ...(g?.kind === 'erase' ? g.ids : [])])
      if (this.sceneDirty || this.hiddenKey !== [...hidden].join()) {
        this.renderer.drawScene(this.store, this.view, hidden)
        this.hiddenKey = [...hidden].join()
      }
      this.sceneDirty = false
      this.minimap?.invalidate()
    }
    const selected = this.selected()
    const creating = g?.kind === 'create' ? g.rect : null
    const anchors = this.anchorItem()
    this.renderer.drawOverlay(this.view, {
      live: g?.kind === 'connect' ? [...live, this.draftConnector(g.from, g.to)]
        : g?.kind === 'draw' ? [penItem({ id: '', type: 'pen', rotation: 0, z: 0, style: this.pen }, g.points)]
        : live,
      uploads: [...this.uploads.values()],
      // While a connector is dragged, the dots sit where it would attach; on hover, just outside.
      anchors: !anchors ? [] : SIDES.map((side) => (g ? sidePort(anchors, side).point : this.dot(anchors, side))),
      target: g?.kind === 'connect' || g?.kind === 'end' ? g.target : g?.kind === 'move' ? g.frame : null,
      guides: this.guides,
      selected,
      handles: !g && selected.length === 1 && this.hasHandles(selected[0]),
      hover: g ? null : this.hover,
      marquee: g?.kind === 'marquee' ? g.rect : creating,
      sizing: g?.kind === 'resize' ? (this.store.get(g.original.id) ?? null) : null,
      bends: !g && selected.length === 1 ? this.bendHandles(selected[0]) : [],
      ghosts: !g && this.hoverDot ? this.quickAddItems(this.hoverDot.item, this.hoverDot.side) : [],
      store: this.store,
      found: this.found ? (this.store.get(this.found) ?? null) : null,
      cell: this.cellCorners(),
      folds: g || this.tool !== 'select' ? [] : [this.hover, ...selected].filter((item, i, all): item is BoardItem => !!item && item.collapsed !== true && all.findIndex((other) => other?.id === item.id) === i && this.foldable(item)).map((item) => foldPoint(item, this.store, this.view.zoom)),
    })
  }

  /** The picked grid cell's corners in board units, for the overlay. */
  private cellCorners(): Point[] | null {
    const cell = this.gridCell()
    if (!cell) return null
    const item = this.store.get(cell.id)!
    const r = cellRect(item, cell.row, cell.column, this.textFit())
    return [
      { x: r.x, y: r.y },
      { x: r.x + r.w, y: r.y },
      { x: r.x + r.w, y: r.y + r.h },
      { x: r.x, y: r.y + r.h },
    ].map((p) => rotate({ x: item.x + p.x, y: item.y + p.y }, center(item), item.rotation))
  }

  private hiddenKey = ''

  private emitState() {
    const boxes = this.selected().map((item) => bounds(item))
    const box = union(boxes)
    const state: EngineState = {
      tool: this.tool,
      shape: this.shape,
      pen: this.pen,
      selection: [...this.selection],
      selectionRect: box ? this.view.rectToScreen(box) : null,
      zoom: this.view.zoom,
      canUndo: this.history.canUndo,
      canRedo: this.history.canRedo,
      busy: !!this.gesture && this.gesture.kind !== 'pan',
      locked: this.selection.size > 0 && this.styledItems(true).every(isLocked),
      canPasteStyle: !!this.copiedStyle,
      canGoBack: this.backStack.length > 0,
      linking: !!this.linking,
      activeLayer: this.activeLayer,
    }
    this.host.onStateChange(state)
  }
}

/** The fields that move an item by (dx, dy): its type's own (a connector moves its free ends), else x and y. */
function translated(item: BoardItem, dx: number, dy: number): Partial<BoardItem> {
  const definition = itemType(item.type)
  return definition.translate ? definition.translate(item, dx, dy) : { x: item.x + dx, y: item.y + dy }
}

/** The image files among dropped or pasted files. */
const imageFiles = (files: FileList | undefined | null): File[] => [...(files ?? [])].filter((file) => file.type.startsWith('image/'))

function pick(item: BoardItem, fields: string[]): Partial<BoardItem> {
  const out: Partial<BoardItem> = {}
  for (const field of fields) out[field] = item[field]
  return out
}

/** A frame or a swimlane: a container with a box of its own, which items land in. */
const isBoxContainer = (item: BoardItem): boolean => {
  const container = itemType(item.type).container
  return container === 'frame' || container === 'pool'
}
