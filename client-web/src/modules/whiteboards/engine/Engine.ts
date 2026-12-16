import { registerBuiltins } from './builtins'
import { exportRegion, type ExportSource } from './export/export'
import { onIconSet } from './icons'
import { onHighlighter } from './highlight'
import { ImageCache } from './images'
import { penItem, simplified, smoothed } from './items/pen'
import { Minimap } from './minimap'
import { frameView, presentOrder } from './present'
import { toolShortcut } from './shortcuts'
import { plainText, richText } from './text'
import { align, distribute, snap, stepOrder, type AlignWay, type DistributeWay, type Guide } from './arrange'
import { boxOf, CLIPBOARD_TYPE, copyOf, deserialize, pasted, serialize, textOf } from './clipboard'
import { balanceBoth, canBeNode, layoutOf, newNodePlace, rootOf, treeMoves, treeParentOf, TREE_LAYOUTS, type TreeLayout } from './tree'
import { AddItems, Batch, History, PatchItems, RemoveItems, patchOf, type Command, type ItemPatch } from './commands'
import { brokenReferences, newReference } from './items/dbtable'
import { bounds, center, contains, corners, rectFrom, toLocal, union, type Point, type Rect } from './geometry'
import type { EngineHost, EngineState, ToolName } from './host'
import { textLayout } from './items/drawText'
import { titleRect } from './items/frame'
import { textHeight } from './items/text'
import { sidePort, type ConnectorEnd } from './items/connector/routing'
import { isLocked, newId, parseDocument, type BoardDocument, type BoardItem, type ItemData, type RawItem } from './model'
import { boardPicture } from './picture'
import { editedText, itemType, savedItem, shapeOf, stylesOf, textItem, textKeyOf, holdsArea, layerOf, type Side, type TextFit, type TextSlot, type TitleWay, type ToolOptions } from './registry'
import { flipped, turning } from './items/card'
import { HANDLE_SIZE, Renderer } from './renderer'
import { ItemStore, byZ } from './store'
import type { RichText } from './text'
import { alignOf, familyOf, valignOf, type Align, type VAlign } from './textLayout'
import { MIN_SIZE, resize, rotation, type Handle } from './transform'
import { Viewport } from './viewport'

type Gesture =
  | { kind: 'pan'; last: Point }
  /** Moving the selection: what moves, as it was when the drag started. */
  | { kind: 'move'; start: Point; originals: BoardItem[]; hit: BoardItem; box: Rect; others: Rect[] }
  | { kind: 'resize'; handle: Exclude<Handle, 'rotate'>; original: BoardItem }
  | { kind: 'rotate'; original: BoardItem }
  /** Dragging a line inside an item (a grid's column, a swimlane's lane). */
  | { kind: 'divide'; original: BoardItem; index: number; start: Point }
  | { kind: 'marquee'; start: Point; rect: Rect; before: string[] }
  | { kind: 'create'; start: Point; rect: Rect }
  /** Drawing a connector from `from` (an item or a point) to the pointer; from a quick-add dot, a click adds there. */
  | { kind: 'connect'; from: ConnectorEnd; start: Point; end: Point; quick?: { item: string; side: Side } }
  /** Dragging one end of a connector onto an item or a free spot. */
  | { kind: 'end'; key: 'from' | 'to'; original: BoardItem }
  /** Drawing a stroke with the pen: its points so far, in board units. */
  | { kind: 'draw'; points: Point[] }
  /** Erasing: the strokes touched so far (hidden meanwhile) and where the pointer was. */
  | { kind: 'erase'; ids: Set<string>; last: Point }
  /** Circling items with the lasso: the line so far, in board units. */
  | { kind: 'lasso'; points: Point[] }

type HandleName = Handle | 'from' | 'to'

/** What the pen tool does: draw, highlight, erase strokes or select what it circles. */
export type PenMode = 'pen' | 'highlighter' | 'eraser' | 'lasso'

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
  /** The text the editor starts with. */
  initial: RichText | undefined
}

const DRAG_THRESHOLD = 3
/** The quick-add dots: how far outside a side they sit and how near the pointer catches one, in screen pixels. */
const DOT_OFFSET = 20
const DOT_HIT = 8
/** How far a quick-add copy lands from its item, in board units, and how many places past others it tries. */
const QUICK_GAP = 80
const QUICK_TRIES = 10
const QUICK_TYPES = new Set(['sticky', 'shape', 'text'])
const SIDES: Side[] = ['top', 'right', 'bottom', 'left']
/** The link mark's size on screen, in pixels. */
const LINK_MARK = 16
const OPPOSITE: Record<Side, Side> = { top: 'bottom', bottom: 'top', left: 'right', right: 'left' }
/** How near another item's edge or center a move snaps, in screen pixels. */
const SNAP = 6
/** How far a duplicate or a paste with the pointer off the board lands from the original. */
const PASTE_OFFSET = 20
const NUDGE = 1
const NUDGE_FAR = 10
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
  /** The board's settings and the items the engine cannot read (malformed), saved back as they came. */
  private board: Record<string, unknown> | undefined
  private readonly kept: RawItem[]
  private selection = new Set<string>()
  private tool: ToolName = 'select'
  /** What the tool places: the shape and its catalog size and colors. */
  private options: ToolOptions = { shape: 'basic.rectangle' }
  private gesture: Gesture | null = null
  private downAt: Point | null = null
  private hover: BoardItem | null = null
  /** The text part being edited, when not the main text (a grid's cell). */
  private slot: string | null = null
  /** The pointer on the board, while it is over it: where a paste lands. */
  private pointer: Point | null = null
  private spaceDown = false
  private sceneDirty = true
  private hiddenKey = ''
  private frame = 0
  private readonly resizeObserver: ResizeObserver
  private readonly cleanup: (() => void)[] = []
  private readonly container: HTMLElement
  private readonly host: EngineHost

  private minimap: Minimap | null = null
  /** The find match outlined on the board. */
  private found: string | null = null
  /** The snapping guides of the move in progress, in board units. */
  private guides: Guide[] = []
  /** The pen tool's mode and the color it draws with. */
  private pen: { mode: PenMode; color: string } = { mode: 'pen', color: 'black' }
  /** The style Ctrl+Alt+C kept: the first styled item's style fields, and a connector's routing. */
  private copiedStyle: Record<string, unknown> | null = null
  /** Shows the board without changing it (an earlier version): dragging pans, and only the zoom keys work. */
  private readonly readOnly: boolean

  constructor(container: HTMLElement, host: EngineHost, document: BoardDocument, options: { readOnly?: boolean } = {}) {
    this.readOnly = !!options.readOnly
    this.container = container
    this.host = host
    registerBuiltins()
    const { board, items, kept } = parseDocument(document, (type) => !!itemType(type).place)
    this.board = board
    this.kept = kept
    this.store = new ItemStore(items)
    this.store.setLayers(board?.layers)
    // Trees written elsewhere (an agent) are laid out as they open; saved with the next change.
    new PatchItems(treeMoves(this.store)).apply(this.store)
    this.history = new History(this.store)
    this.renderer = new Renderer(container, host)
    // Heights written elsewhere (a template, an agent) follow their content as they open; saved with the next change.
    const refits = this.store.all().filter((item) => itemType(item.type).fitHeight).map((item) => [item, this.fitHeight(item).h] as const)
    new PatchItems(refits.filter(([item, h]) => h !== item.h).map(([item, h]) => patchOf(item, { h }))).apply(this.store)
    if (host.loadImage) {
      const load = host.loadImage.bind(host)
      this.renderer.images = new ImageCache<ImageBitmap>((id, size) => load(id, size), () => this.requestRender(true))
    }
    // An icon pack arriving draws the icons that waited for it.
    this.cleanup.push(onIconSet(() => this.requestRender(true)))
    this.cleanup.push(onHighlighter(() => this.requestRender(true)))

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
    on('pointerleave', () => {
      this.pointer = null
      this.setHover(null)
    })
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
    this.showStart()
  }

  // ── Public API ────────────────────────────────────────────────────────────

  getDocument(): BoardDocument {
    const items = [...this.kept, ...this.store.all().map(savedItem)].sort((a, b) => Number(a.z) - Number(b.z))
    return { version: 1, ...(this.board ? { board: this.board } : {}), items }
  }

  /** The board drawn whole (its picture), with the host given (the light theme, whoever takes it). */
  picture(host: EngineHost) {
    return boardPicture(this.store, host, this.renderer.images ?? undefined)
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
    // What frames and groups hold goes with them, and so do the connectors attached (as in the API)…
    const ids = new Set([...items, ...this.store.descendants(items.map((item) => item.id))].map((item) => item.id))
    // A tree node takes its branch.
    for (const id of [...ids]) for (const node of this.store.branch(id)) ids.add(node.id)
    for (const item of this.store.attachedTo(ids)) ids.add(item.id)
    // …and the groups left empty.
    const gone = [...[...ids].map((id) => this.store.get(id)!), ...this.leftEmpty(ids)]
    this.selection.clear()
    this.run(new RemoveItems(gone))
  }

  /** Sets an item's text; a free text left empty goes away, as in other boards. */
  setText(id: string, text: RichText): void {
    const item = this.store.get(id)
    if (!item || isLocked(item)) return
    const type = itemType(item.type)
    if (this.slot) {
      const data = type.withSlotText!(item, this.slot, text)
      if (JSON.stringify(data) !== JSON.stringify(item.data)) this.run(new PatchItems(this.fitHeights([patchOf(item, { data })])))
      return
    }
    if (type.autoHeight && !type.plainText && !text.length) return this.run(new RemoveItems([item]))
    const key = textKeyOf(item)
    const value = type.plainText ? plainText(text) : text
    if (JSON.stringify(item.data[key] ?? []) === JSON.stringify(value)) return
    const data: ItemData = { ...item.data, [key]: type.plainText || text.length || key === 'text' ? value : undefined }
    if (data[key] === undefined) delete data[key]
    this.run(new PatchItems(this.fitHeights([patchOf(item, { data })])))
  }

  /** Sets one style field of an item (the text editor's alignment buttons). */
  setStyle(id: string, key: string, value: string): void {
    const item = this.store.get(id)
    if (!item || isLocked(item) || item.data.style?.[key] === value) return
    this.run(new PatchItems([patchOf(item, { data: { ...item.data, style: { ...item.data.style, [key]: value } } })]))
  }

  /**
   * What the selection bar styles: the selected items and what their groups hold (a frame's own items are left alone),
   * unlocked, of types that take styles.
   */
  private styled(): BoardItem[] {
    const picked = this.selected()
    const inGroups = this.store.descendants(picked.filter((item) => itemType(item.type).container === 'group').map((item) => item.id))
    return [...picked, ...inGroups].filter((item) => !isLocked(item) && stylesOf(item).length)
  }

  /** The style fields every styled item takes, and the first one's values (`routing` from its data). */
  private selectionStyle(): { keys: string[]; values: Record<string, unknown> } {
    const items = this.styled()
    if (!items.length) return { keys: [], values: {} }
    const keys = items.reduce((common, item) => common.filter((k) => stylesOf(item).includes(k)), stylesOf(items[0]))
    const [only] = items
    // One tree node: fold its branch; on a root, pick the layout.
    if (items.length === 1 && this.store.childrenOf(only.id).length) keys.push('collapse', ...(treeParentOf(only) ? [] : ['treeLayout']))
    return { keys, values: { ...only.data, ...only.data.style, collapsed: only.tree?.collapsed === true, treeLayout: layoutOf(only) } }
  }

  /**
   * Sets one style field on every styled item that takes it; `routing` goes to `data` and drops the bends, `language`
   * goes to `data`, and `flip` turns cards.
   */
  setSelectionStyle(key: string, value: string | number | boolean): void {
    if (key === 'flip') return this.flipSelection()
    if (key === 'collapse' || key === 'treeLayout') return this.setTree(key, value)
    const commanded = this.styled().filter((item) => itemType(item.type).commands?.[key])
    if (commanded.length) {
      const patches = commanded.map((item) => patchOf(item, { data: itemType(item.type).commands![key](item, value) }))
      return this.run(new PatchItems(this.fitHeights(patches)))
    }
    const patches = this.styled()
      .filter((item) => stylesOf(item).includes(key))
      .map((item) => {
        if (key === 'language') return patchOf(item, { data: { ...item.data, language: value } })
        if (key !== 'routing') return patchOf(item, { data: { ...item.data, style: { ...item.data.style, [key]: value } } })
        const data: ItemData = { ...item.data, routing: value }
        delete data.waypoints
        return patchOf(item, { data })
      })
    if (patches.length) this.run(new PatchItems(this.fitHeights(patches)))
  }

  /** Keeps the first selected item's style, to paste on others. */
  copyStyle(): void {
    const [first] = this.styled()
    if (!first) return
    this.copiedStyle = { ...first.data.style, ...(typeof first.data.routing === 'string' ? { routing: first.data.routing } : {}) }
    this.emitState()
  }

  /** Gives the selected items the copied style, each only the fields its type takes; one undo step. */
  pasteStyle(): void {
    const copied = this.copiedStyle
    if (!copied) return
    const patches = this.styled().flatMap((item) => {
      const keys = stylesOf(item).filter((key) => key in copied)
      if (!keys.length) return []
      const data: ItemData = { ...item.data, style: { ...item.data.style } }
      for (const key of keys) {
        if (key === 'routing') {
          data.routing = copied.routing
          delete data.waypoints
        } else data.style![key] = copied[key]
      }
      return [patchOf(item, { data })]
    })
    if (patches.length) this.run(new PatchItems(this.fitHeights(patches)))
  }

  /** Folds or opens the selected node's branch, or sets its tree's layout (`both` splits the children to the sides). */
  private setTree(key: 'collapse' | 'treeLayout', value: unknown): void {
    const [node] = this.selected()
    if (!node || isLocked(node)) return
    if (key === 'collapse') return this.run(new PatchItems([patchOf(node, { tree: { ...node.tree, collapsed: node.tree?.collapsed ? undefined : true } })]))
    const layout = value as TreeLayout
    if (!TREE_LAYOUTS.includes(layout) || layoutOf(node) === layout) return
    const sides = layout === 'both' ? balanceBoth(node, this.store.childrenOf(node.id)) : []
    this.run(new PatchItems([patchOf(node, { tree: { ...node.tree, layout } }), ...sides]))
  }

  /**
   * Adds a node to a tree: a child of the item (it becomes a root when in no tree) or a sibling after it, like it
   * without its text; then edits it. The root takes a layout the first time: down for org shapes, right otherwise.
   */
  addNode(id: string, how: 'child' | 'sibling'): void {
    const node = this.store.get(id)
    if (this.readOnly || !node || isLocked(node) || !canBeNode(node)) return
    const parent = how === 'child' ? node : this.store.get(treeParentOf(node) ?? '')
    if (!parent) return
    const get = (key: string) => this.store.get(key)
    const commands: Command[] = []
    let root = rootOf(parent, get)
    const setup: ItemPatch[] = []
    if (!root.tree?.layout) {
      const layout = typeof root.data.shape === 'string' && root.data.shape.startsWith('org.') ? 'down' : 'right'
      root = { ...root, tree: { ...root.tree, layout } }
      setup.push(patchOf(this.store.get(root.id)!, { tree: root.tree }))
    }
    if (parent.tree?.collapsed) setup.push(patchOf(parent, { tree: { ...(parent.id === root.id ? root.tree : parent.tree), collapsed: undefined } }))
    if (setup.length) commands.push(new PatchItems(setup))
    const data = { ...node.data }
    delete data.text
    const at = newNodePlace(parent, how === 'sibling' ? node : null, this.store.childrenOf(parent.id), root, node)
    const item: BoardItem = { id: newId(), type: node.type, ...at, w: node.w, h: node.h, rotation: 0, z: this.store.topZ() + 1, parent: node.parent, tree: { parent: parent.id }, data }
    commands.push(new AddItems([item]))
    this.run(commands.length > 1 ? new Batch(commands) : commands[0])
    this.editText(item.id)
  }

  /**
   * A tree node dropped alone: on another node (not in its own branch) it moves there as that node's child; far from
   * its tree it leaves it and roots its branch.
   */
  private treeDrop(hit: BoardItem): ItemPatch[] {
    const node = this.store.get(hit.id)
    if (this.selection.size !== 1 || !node || !canBeNode(node)) return []
    const branch = new Set([node.id, ...this.store.branch(node.id).map((item) => item.id)])
    const middle = { ...center(this.store.box(node.id)!), w: 0, h: 0 }
    const target = this.store.inRect(middle).filter((item) => canBeNode(item) && !branch.has(item.id) && !this.store.isHidden(item.id) && contains(item, middle)).pop()
    const parent = treeParentOf(node)
    if (target) return target.id === parent ? [] : [patchOf(node, { tree: { ...node.tree, parent: target.id, layout: undefined } })]
    if (!parent) return []
    const root = rootOf(node, (key) => this.store.get(key))
    const tree = [root, ...this.store.branch(root.id)].filter((item) => !branch.has(item.id))
    const near = union(tree.map((item) => this.store.box(item.id)!))
    if (!near) return []
    const away = 120
    const outside = !contains({ x: near.x - away, y: near.y - away, w: near.w + away * 2, h: near.h + away * 2 }, middle)
    return outside ? [patchOf(node, { tree: { ...node.tree, parent: undefined, layout: layoutOf(root) } })] : []
  }

  /** Turns the selected cards, drawing the turn until it ends. */
  private flipSelection(): void {
    const cards = this.styled().filter((item) => stylesOf(item).includes('flip'))
    if (!cards.length) return
    this.run(new PatchItems(cards.map((item) => patchOf(item, { data: flipped(item) }))))
    const tick = () => {
      this.requestRender(true)
      if (turning()) requestAnimationFrame(tick)
    }
    requestAnimationFrame(tick)
  }

  /** Locks the selection, or unlocks it when any of it is locked. */
  toggleLock(): void {
    const items = this.selected()
    const lock = !items.some(isLocked)
    if (items.length) this.run(new PatchItems(items.map((item) => patchOf(item, { locked: lock || undefined }))))
  }

  /** Lines up (align) or spaces out (distribute, three or more) the selected items, each moving with what it holds. */
  arrange(way: AlignWay | DistributeWay): void {
    const items = this.selected().filter((item) => !isLocked(item))
    if (items.length < (way === 'horizontal' || way === 'vertical' ? 3 : 2)) return
    const boxes = new Map(items.map((item) => [item.id, this.store.box(item.id)!]))
    const shifts = way === 'horizontal' || way === 'vertical' ? distribute(boxes, way) : align(boxes, way)
    const patches: ItemPatch[] = []
    for (const [id, { dx, dy }] of shifts) {
      if (!dx && !dy) continue
      for (const item of [this.store.get(id)!, ...this.store.descendants([id])]) {
        if (itemType(item.type).container === 'group' || isLocked(item)) continue
        patches.push(patchOf(item, pick(moveBy(item, dx, dy), ['x', 'y', 'data'])))
      }
    }
    if (patches.length) this.run(new PatchItems(patches))
  }

  /** Moves the selection one step up (past the nearest item it overlaps) or down. */
  stepOrder(up: boolean): void {
    const block = this.block()
    const ids = new Set(block.map((item) => item.id))
    // Frames order among frames, pools among pools, the rest among the rest.
    const layer = Math.max(...block.map(layerOf))
    const all = [...this.store.all()].sort(byZ).filter((item) => layerOf(item) === layer)
    const zs = stepOrder(all, ids, (id) => this.store.box(id)!, up)
    if (zs.size) this.run(new PatchItems([...zs].map(([id, z]) => patchOf(this.store.get(id)!, { z }))))
  }

  /** Shows or hides the minimap in the bottom-right corner. */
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

  /**
   * The ids of the items whose text holds the query, case and accents left out, top to bottom and left to right.
   * ponytail: position order, not a frame-aware reading order; enough until a list panel needs one.
   */
  find(query: string): string[] {
    const q = folded(query.trim())
    if (!q) return []
    return this.store
      .all()
      .filter((item) => folded(plainText(item.data.code ?? item.data[textKeyOf(item)]) + '\n' + plainText(item.data.back) + '\n' + String(item.data.title ?? '')).includes(q))
      .map((item) => ({ item, box: this.store.box(item.id)! }))
      .sort((a, b) => a.box.y - b.box.y || a.box.x - b.box.x)
      .map(({ item }) => item.id)
  }

  /** Outlines a find match and brings it into view; null clears it. */
  showFound(id: string | null): void {
    this.found = id
    const box = id ? this.store.box(id) : undefined
    if (box) {
      const seen = this.view.visible(this.renderer.width, this.renderer.height)
      if (!contains(seen, box)) {
        this.view.x = box.x + box.w / 2 - this.renderer.width / 2 / this.view.zoom
        this.view.y = box.y + box.h / 2 - this.renderer.height / 2 / this.view.zoom
      }
      this.viewChanged()
    } else this.requestRender(false)
  }

  /** Sets or (undefined) takes out the link of the selected unlocked items; one undo step. */
  setLink(link: string | undefined): void {
    const patches = this.selected().filter((item) => !isLocked(item) && item.link !== link).map((item) => patchOf(item, { link }))
    if (patches.length) this.run(new PatchItems(patches))
  }

  /** Follows an item's link: a web or mail address opens in a new tab, `item:<id>` shows that item (a frame whole). */
  private followLink(link: string) {
    if (!link.startsWith('item:')) return void window.open(link, '_blank', 'noopener,noreferrer')
    const target = this.store.get(link.slice(5))
    if (!target) return
    if (itemType(target.type).container === 'frame') this.showFrame(target.id)
    else {
      const box = this.store.box(target.id)!
      this.view.x = box.x + box.w / 2 - this.renderer.width / 2 / this.view.zoom
      this.view.y = box.y + box.h / 2 - this.renderer.height / 2 / this.view.zoom
      this.viewChanged()
    }
    this.select([target.id])
  }

  /** Where the link marks of the linked items in view are on screen: above the top-right corner. */
  private linkMarks(): { item: BoardItem; at: Point }[] {
    return this.store
      .inRect(this.view.visible(this.renderer.width, this.renderer.height))
      .filter((item) => item.link && !itemType(item.type).line && !this.store.isHidden(item.id))
      .map((item) => {
        const corner = this.view.toScreen(corners(item)[1])
        return { item, at: { x: corner.x - LINK_MARK / 2, y: corner.y - LINK_MARK / 2 - 4 } }
      })
  }

  private linkAt(screen: Point): BoardItem | null {
    const mark = this.linkMarks().find(({ at }) => Math.abs(at.x - screen.x) <= LINK_MARK / 2 && Math.abs(at.y - screen.y) <= LINK_MARK / 2)
    return mark?.item ?? null
  }

  /** The board's frames in presenting order. */
  frames(): BoardItem[] {
    const frames = this.store.all().filter((item) => itemType(item.type).container === 'frame')
    // A board with slides presents them; its frames are then just areas.
    const slides = frames.filter((item) => item.type === 'slide')
    return presentOrder(slides.length ? slides : frames)
  }

  /** Puts slides (or frames) in this presenting order: `order` 1, 2, 3… as one undo step. */
  setOrder(ids: string[]): void {
    if (this.readOnly) return
    const patches = ids.flatMap((id, i) => {
      const item = this.store.get(id)
      return item && item.data.order !== i + 1 ? [patchOf(item, { data: { ...item.data, order: i + 1 } })] : []
    })
    if (patches.length) this.run(new PatchItems(patches))
  }

  /** Shows a frame whole and as big as it fits (present mode). */
  showFrame(id: string): void {
    const frame = this.store.get(id)
    if (!frame) return
    Object.assign(this.view, frameView(frame, this.renderer.width, this.renderer.height))
    this.viewChanged()
  }

  /** The one frame selected (or the frame of the one item selected), if any. */
  selectedFrame(): BoardItem | null {
    const [only, ...rest] = this.selected()
    if (!only || rest.length) return null
    for (let at: BoardItem | undefined = only; at; at = at.parent ? this.store.get(at.parent) : undefined) if (itemType(at.type).container === 'frame') return at
    return null
  }

  /**
   * What to export: the whole board, the selected frame (with what overlaps it), or the selection with what its frames
   * and groups hold; drawn with `host` (the light theme). Null when there is nothing.
   */
  exportSource(what: 'board' | 'frame' | 'selection', host: EngineHost): ExportSource | null {
    let region: Rect | null
    let keep: Set<string> | null = null
    if (what === 'board') region = exportRegion(this.store.all().map((item) => this.store.box(item.id)!))
    else if (what === 'frame') {
      const frame = this.selectedFrame()
      region = frame && exportRegion([frame])
    } else {
      const ids = [...this.selection]
      keep = new Set([...ids, ...this.store.descendants(ids).map((item) => item.id)])
      region = exportRegion([...keep].map((id) => this.store.box(id)).filter((box): box is Rect => !!box))
    }
    if (!region) return null
    const items = this.store.inRect(region).filter((item) => (!keep || keep.has(item.id)) && !this.store.isHidden(item.id))
    return { items, region, host, images: this.renderer.images ?? undefined }
  }

  /** One source per frame, in presenting order, for a PDF of the board. */
  frameSources(host: EngineHost): ExportSource[] {
    return this.frames().map((frame) => {
      const region = exportRegion([frame])!
      return { items: this.store.inRect(region).filter((item) => !this.store.isHidden(item.id)), region, host, images: this.renderer.images ?? undefined }
    })
  }

  /** A frame's title, from the input the host opened; nothing when unchanged. */
  setTitle(id: string, title: string, key: string | null = null): void {
    const item = this.store.get(id)
    if (!item || isLocked(item) || this.titleOf(id, key) === title) return
    const data = key === null ? { ...item.data, title } : itemType(item.type).withTitle!(item, key, title)
    this.run(new PatchItems(this.fitHeights([patchOf(item, { data })])))
  }

  /** The title Enter or Tab moves to after `key` (a database table's next cell, or a new column), or null. */
  nextTitle(id: string, key: string, way: TitleWay): string | null {
    const item = this.store.get(id)
    const next = item && !isLocked(item) ? itemType(item.type).nextTitle?.(item, key, way) : null
    if (!item || !next) return null
    if (next.data) this.run(new PatchItems(this.fitHeights([patchOf(item, { data: next.data })])))
    return next.key
  }

  /** An item's title: a frame's, or one of its type's titles by key. */
  titleOf(id: string, key: string | null = null): string {
    const item = this.store.get(id)
    if (!item) return ''
    return key === null ? String(item.data.title ?? '') : (itemType(item.type).titleText?.(item, key) ?? '')
  }

  /** Where the title input goes on screen: the band above a frame. */
  titleFrame(id: string, key: string | null = null): Rect | null {
    const item = this.store.get(id)
    if (!item) return null
    if (key === null) return this.view.rectToScreen(titleRect(item, this.view.zoom))
    // ponytail: the input is not turned with a rotated item; swimlanes never turn, grids seldom do.
    const box = itemType(item.type).titles?.(item).find((t) => t.key === key)?.box
    return box ? this.view.rectToScreen({ ...box, x: item.x + box.x, y: item.y + box.y }) : null
  }

  /** Puts the selection (two or more items, no frames) in a new group, selected. */
  group(): void {
    const items = this.selected().filter((item) => itemType(item.type).container !== 'frame' && !isLocked(item))
    if (items.length < 2) return
    const emptied = this.leftEmpty(new Set(items.map((item) => item.id)))
    const gone = new Set(emptied.map((g) => g.id))
    // The new group sits where its items sat, past any group they leave empty.
    const parents = new Set(items.map((item) => item.parent))
    let parent = parents.size === 1 ? [...parents][0] : undefined
    while (parent && gone.has(parent)) parent = this.store.get(parent)?.parent
    const group: BoardItem = { id: newId(), type: 'group', x: 0, y: 0, w: 0, h: 0, rotation: 0, z: Math.max(...items.map((i) => i.z)), data: {} }
    if (parent) group.parent = parent
    this.run(new Batch([new AddItems([group]), new PatchItems(items.map((item) => patchOf(item, { parent: group.id }))), new RemoveItems(emptied)]))
    this.select([group.id])
  }

  /** Dissolves the selected groups; their members go to the group's own parent and stay selected. */
  ungroup(): void {
    const groups = this.selected().filter((item) => itemType(item.type).container === 'group' && !isLocked(item))
    if (!groups.length) return
    const members = groups.flatMap((g) => this.store.membersOf(g.id).map((m) => ({ m, parent: g.parent })))
    this.run(new Batch([new PatchItems(members.map(({ m, parent }) => patchOf(m, { parent }))), new RemoveItems(groups)]))
    this.select(members.map(({ m }) => m.id))
  }

  /** Puts the selection, with what it holds, above everything else (frames stay under the rest). */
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

  /** A copy of the selection a little right and down, selected. */
  duplicate(): void {
    if (this.selection.size) this.paste(copyOf([...this.selection], this.store), null)
  }

  /** Hides an item's text on the canvas while the HTML editor shows it. */
  setEditing(id: string | null): void {
    this.renderer.editing = id
    this.renderer.editingSlot = id ? this.slot : null
    this.requestRender(true)
  }

  /** Where the HTML text editor goes over an item, or null when it holds no text. */
  editorFrame(id: string): EditorFrame | null {
    const found = this.store.get(id)
    if (!found) return null
    const type = itemType(found.type)
    const slot = this.slot
    // A slot is edited as the item with the slot's text, in the slot's box.
    const item = slot ? { ...found, data: { ...found.data, text: type.slotText?.(found, slot) } } : found
    const text = slot ? type.slots?.(found, this.textFit()).find((s) => s.key === slot)?.box : type.textBox(found)
    if (!text) return null
    const grow = !!type.autoHeight
    const style = textItem(item).data.style
    const { size } = textLayout(textItem(item), text, this.renderer.layout, this.renderer.measure, this.host.fontFamily)
    return {
      initial: slot ? item.data.text : editedText(found),
      rect: this.view.rectToScreen(item), rotation: item.rotation, zoom: this.view.zoom, text, grow, size,
      // A shape's compartment starts at its top left; the main text, and a grid's cells, keep the item's alignment.
      valign: grow || (slot && slot !== textKeyOf(found)) ? 'top' : valignOf(style),
      align: slot && slot !== textKeyOf(found) && !grow ? 'left' : alignOf(style), family: familyOf(style, this.host.fontFamily),
    }
  }

  item(id: string): BoardItem | undefined {
    return this.store.get(id)
  }

  /** Replaces an item's `data` (a side panel's edit), as one undo step. */
  setData(id: string, data: ItemData): void {
    const item = this.store.get(id)
    if (!item || isLocked(item) || this.readOnly) return
    this.run(new PatchItems(this.fitHeights([patchOf(item, { data })])))
  }

  /** One of the board's own settings (`board` in the document). */
  setting(key: string): unknown {
    return this.board?.[key]
  }

  /** Changes a board setting. ponytail: not an undo step; settings are few and set from a panel. */
  setSetting(key: string, value: unknown): void {
    if (this.readOnly) return
    // Undefined takes the setting out.
    const board = { ...this.board, [key]: value }
    if (value === undefined) delete board[key]
    this.board = board
    if (key === 'layers') {
      this.store.setLayers(value)
      this.selection = new Set([...this.selection].filter((id) => !this.store.isHidden(id)))
    }
    this.changed()
  }

  /** Puts the selection (whole groups and frames with what they hold) on a layer; null is the base layer. */
  moveSelectionToLayer(layer: string | null): void {
    if (this.readOnly) return
    const ids = [...this.selection]
    const items = [...ids.map((id) => this.store.get(id)), ...this.store.descendants(ids)].filter((item): item is BoardItem => !!item)
    const patches = items.filter((item) => (item.layer ?? null) !== layer).map((item) => patchOf(item, { layer: layer ?? undefined }))
    if (patches.length) this.run(new PatchItems(patches))
  }

  /** Takes a layer away; its items go to the base layer (one undo step for them, the layer list itself is a setting). */
  removeLayer(id: string): void {
    if (this.readOnly) return
    const patches = this.store.all().filter((item) => item.layer === id).map((item) => patchOf(item, { layer: undefined }))
    if (patches.length) this.run(new PatchItems(patches))
    const layers = (this.board?.layers as { id: string }[] | undefined)?.filter((l) => l.id !== id)
    this.setSetting('layers', layers?.length ? layers : undefined)
  }

  /** Keeps what is on screen now as the view the board opens at. */
  saveStartView(): void {
    const { x, y, w, h } = this.view.visible(this.renderer.width, this.renderer.height)
    const round = (n: number) => Math.round(n)
    this.setSetting('view', { x: round(x), y: round(y), w: Math.max(1, round(w)), h: Math.max(1, round(h)) })
  }

  /** The view the board opens at (`board.view`), or every item. */
  showStart(): void {
    const view = this.board?.view as Rect | undefined
    if (view && [view.x, view.y, view.w, view.h].every((n) => typeof n === 'number') && view.w > 0 && view.h > 0) {
      this.view.fit(view, this.renderer.width, this.renderer.height)
      this.viewChanged()
    } else this.fit()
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
    this.minimap?.destroy()
    this.renderer.images?.clear()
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

    const linked = e.button === 0 && !this.spaceDown && this.tool === 'select' ? this.linkAt(screen) : null
    if (linked) {
      this.downAt = null
      return this.followLink(linked.link!)
    }
    if (e.button === 1 || this.spaceDown || this.readOnly) {
      this.gesture = { kind: 'pan', last: screen }
      this.updateCursor()
      return
    }
    if (this.tool === 'connector') {
      const target = this.targetAt(board)
      this.gesture = { kind: 'connect', from: target ? { item: target.id, anchor: 'auto' } : board, start: board, end: board }
      return
    }
    if (this.tool === 'pen') {
      if (this.pen.mode === 'eraser') {
        this.gesture = { kind: 'erase', ids: new Set(), last: board }
        this.erase(this.gesture, board)
      } else if (this.pen.mode === 'lasso') this.gesture = { kind: 'lasso', points: [board] }
      else this.gesture = { kind: 'draw', points: [board] }
      return
    }
    if (this.tool !== 'select') {
      this.gesture = { kind: 'create', start: board, rect: { ...board, w: 0, h: 0 } }
      return
    }

    const clicked = e.shiftKey ? null : this.itemAt(board)
    const changed = clicked && !isLocked(clicked) ? itemType(clicked.type).click?.(clicked, toLocal(clicked, board), this.textFit()) : null
    if (changed) {
      this.downAt = null
      return this.run(new PatchItems(this.fitHeights([patchOf(clicked!, { data: changed })])))
    }

    const [only, ...rest] = this.selected()
    const handle = only && !rest.length && !isLocked(only) ? this.handleAt(only, screen) : null
    const dot = handle ? null : this.dotAt(screen)
    if (dot) this.gesture = { kind: 'connect', from: { item: dot.item, anchor: dot.side }, start: board, end: board, quick: dot }
    else if (handle === 'from' || handle === 'to') this.gesture = { kind: 'end', key: handle, original: only }
    else if (handle === 'rotate') this.gesture = { kind: 'rotate', original: only }
    else if (handle) this.gesture = { kind: 'resize', handle, original: only }
    else if (this.dividerAt(board)) {
      const { item, index } = this.dividerAt(board)!
      this.gesture = { kind: 'divide', original: item, index, start: toLocal(item, board) }
    } else {
      const hit = this.pick(this.itemAt(board))
      if (hit) {
        if (e.shiftKey) {
          if (this.selection.has(hit.id)) this.selection.delete(hit.id)
          else this.selection.add(hit.id)
        } else if (!this.selection.has(hit.id)) this.selection = new Set([hit.id])
        const originals = this.moving()
        if (originals.length) this.gesture = { kind: 'move', start: board, originals, hit, ...this.snapTargets(originals) }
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
    this.pointer = board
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
    if (g.kind === 'erase') return this.erase(g, board)
    if (!this.downAt || Math.hypot(screen.x - this.downAt.x, screen.y - this.downAt.y) < DRAG_THRESHOLD) return

    switch (g.kind) {
      case 'move': {
        let dx = board.x - g.start.x
        let dy = board.y - g.start.y
        // Alt moves freely.
        const snapped = e.altKey ? null : snap({ ...g.box, x: g.box.x + dx, y: g.box.y + dy }, g.others, SNAP / this.view.zoom)
        this.guides = snapped?.guides ?? []
        dx += snapped?.dx ?? 0
        dy += snapped?.dy ?? 0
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
        this.store.set(this.fitHeight({ ...g.original, ...resize(g.original, g.handle, board, e.shiftKey || !!itemType(g.original.type).keepRatio) }))
        break
      case 'divide':
        this.store.set(this.fitHeight({ ...g.original, data: itemType(g.original.type).divider!.move(g.original, g.index, toLocal(g.original, board), g.start, this.textFit()) }))
        break
      case 'rotate':
        // Shift turns in steps of 15°.
        this.store.set({ ...g.original, rotation: rotation(g.original, board, e.shiftKey) })
        break
      case 'marquee': {
        g.rect = rectFrom(g.start, board)
        // A group is taken whole, as a click takes it, once all of it is inside.
        const inside = new Set(this.store.inRect(g.rect).map((item) => this.outermost(item)))
        const taken = [...inside].filter((item) => !this.store.isHidden(item.id) && !this.store.isLayerLocked(item) && contains(g.rect, this.store.box(item.id)!))
        this.selection = new Set([...g.before, ...taken.map((item) => item.id)])
        this.emitState()
        break
      }
      case 'create':
        g.rect = rectFrom(g.start, board)
        break
      case 'draw':
        g.points.push(smoothed(g.points[g.points.length - 1], board))
        break
      case 'lasso':
        g.points.push(board)
        break
    }
    this.requestRender(false)
    if (g.kind === 'move' || g.kind === 'resize' || g.kind === 'rotate' || g.kind === 'end') this.emitState()
  }

  private onPointerUp(e: PointerEvent) {
    const g = this.gesture
    this.gesture = null
    this.guides = []
    if (this.container.hasPointerCapture(e.pointerId)) this.container.releasePointerCapture(e.pointerId)
    if (!g) return
    const screen = this.local(e)
    const moved = !!this.downAt && Math.hypot(screen.x - this.downAt.x, screen.y - this.downAt.y) >= DRAG_THRESHOLD

    if (g.kind === 'move' || g.kind === 'resize' || g.kind === 'rotate' || g.kind === 'end' || g.kind === 'divide') {
      const originals = g.kind === 'move' ? g.originals : [g.original]
      const fields = g.kind === 'move' ? ['x', 'y', 'data'] : g.kind === 'end' ? ['data'] : g.kind === 'divide' ? ['data', 'h'] : ['x', 'y', 'w', 'h', 'rotation']
      const patches = originals.map((o) => ({ id: o.id, before: pick(o, fields), after: pick(this.store.get(o.id)!, fields) }))
      if (moved) {
        const commands: Command[] = [new PatchItems(patches)]
        // A moved item joins the frame its center lands in, or leaves its own; a resized frame takes in and lets go.
        const join = new PatchItems([
          ...(g.kind === 'move' ? this.joins([...this.selection], new Set(originals.map((o) => o.id))) : g.kind === 'resize' ? this.refill(g.original.id) : []),
          ...(g.kind === 'move' ? this.treeDrop(g.hit) : []),
        ])
        if (join.patches.length) {
          join.apply(this.store)
          commands.push(join)
        }
        this.commit(commands.length > 1 ? new Batch(commands) : commands[0])
        this.changed()
      } else if (g.kind === 'move' && !e.shiftKey) {
        // A click on one item of a selection selects just that one.
        if (this.selection.size > 1) this.select([g.hit.id])
      }
    } else if (g.kind === 'create') this.create(moved ? g.rect : null, g.start)
    else if (g.kind === 'connect' && moved) this.connect(g.from, this.view.toBoard(screen), g.start)
    else if (g.kind === 'connect' && g.quick) this.quickAdd(g.quick.item, g.quick.side)
    else if (g.kind === 'draw') this.addStroke(g.points)
    else if (g.kind === 'erase') this.removeStrokes(g.ids)
    else if (g.kind === 'lasso') this.lassoSelect(g.points)

    this.updateCursor(screen)
    this.requestRender(true)
    this.emitState()
  }

  private onDoubleClick(e: MouseEvent) {
    if (this.tool !== 'select' || this.readOnly) return
    const hit = this.itemAt(this.view.toBoard(this.local(e)))
    if (!hit) return
    if (isLocked(hit)) return this.select([hit.id])
    if (itemType(hit.type).container === 'frame') {
      this.select([hit.id])
      return this.host.onEditTitle(hit, null)
    }
    const board = this.view.toBoard(this.local(e))
    const title = this.titleAt(hit, board)
    if (title !== null) {
      this.select([hit.id])
      return this.host.onEditTitle(hit, title)
    }
    // A double click picks a group's member itself.
    if (itemType(hit.type).slots) this.editText(hit.id, this.slotAt(hit, board))
    else if (itemType(hit.type).textBox(hit)) this.editText(hit.id)
    else this.select([hit.id])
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
    if (this.readOnly && (mod || !['+', '=', '-', '0', '1'].includes(key))) return
    if (key === ' ') {
      this.spaceDown = true
      this.updateCursor()
    } else if (mod && key === 'z') {
      if (e.shiftKey) this.redo()
      else this.undo()
    } else if (mod && key === 'y') {
      this.redo()
    } else if (mod && key === 'g') {
      if (e.shiftKey) this.ungroup()
      else this.group()
    } else if (mod && key === 'f' && this.host.onFind) {
      this.host.onFind()
    } else if (!mod && e.key === '?' && this.host.onShortcuts) {
      this.host.onShortcuts()
    } else if (mod && e.altKey && (e.code === 'KeyC' || e.code === 'KeyV')) {
      if (e.code === 'KeyC') this.copyStyle()
      else this.pasteStyle()
    } else if (mod && e.shiftKey && key === 'l') {
      this.toggleLock()
    } else if (mod && key === 'd') {
      this.duplicate()
    } else if (mod && (key === ']' || key === '}')) {
      // Shift turns "a step" into "all the way"; the braces are what Shift gives on some layouts.
      if (e.shiftKey) this.bringToFront()
      else this.stepOrder(true)
    } else if (mod && (key === '[' || key === '{')) {
      if (e.shiftKey) this.sendToBack()
      else this.stepOrder(false)
    } else if (mod && key === 'a') {
      this.select(this.store.all().filter((item) => !this.store.isHidden(item.id) && !this.store.isLayerLocked(item)).map((item) => item.id))
    } else if (key === 'delete' || key === 'backspace') {
      this.deleteSelection()
    } else if (key === 'escape') {
      if (this.tool !== 'select') this.setTool('select')
      else this.select([])
    } else if (key === 'tab' && !mod) {
      // Tab moves the focus on, unless one tree node (or an item that can start a tree) is selected.
      const [only, ...rest] = this.selected()
      if (!only || rest.length || !canBeNode(only)) return
      e.preventDefault()
      this.addNode(only.id, e.shiftKey ? 'sibling' : 'child')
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
    } else if (!mod && !e.altKey && toolShortcut(key)) {
      const { tool, shape } = toolShortcut(key)!
      this.setTool(tool!, shape ? { shape } : undefined)
    } else {
      return
    }
    e.preventDefault()
  }

  private nudge(key: string, step: number) {
    const dx = key === 'arrowleft' ? -step : key === 'arrowright' ? step : 0
    const dy = key === 'arrowup' ? -step : key === 'arrowdown' ? step : 0
    const patches = this.moving().map((item) => patchOf(item, moveBy(item, dx, dy)))
    if (patches.length) this.run(new PatchItems(patches))
  }

  // ── Helpers ───────────────────────────────────────────────────────────────

  /** Sets the pen tool's mode and color (the toolbar's pen menu). */
  setPen(mode: PenMode, color: string): void {
    this.pen = { mode, color }
  }

  /** What the pen draws with; the style bar changes a stroke afterwards. */
  private penStyle() {
    return { stroke: this.pen.color, strokeWidth: 'm' }
  }

  /** The stroke the pen drew, simplified, as one item; the pen stays picked. */
  private addStroke(points: Point[]) {
    const item = penItem({ id: newId(), z: this.store.topZ() + 1 }, this.penStyle(), simplified(points, 0.75 / this.view.zoom), this.pen.mode === 'highlighter')
    const add = new AddItems([item])
    add.apply(this.store)
    const join = new PatchItems(this.joins([item.id], new Set()))
    join.apply(this.store)
    this.commit(join.patches.length ? new Batch([add, join]) : add)
    this.changed()
  }

  /** Takes in the unlocked strokes the eraser passes over between its last point and `to` (every few pixels). */
  private erase(g: { ids: Set<string>; last: Point }, to: Point) {
    const step = 4 / this.view.zoom
    const steps = Math.max(1, Math.ceil(Math.hypot(to.x - g.last.x, to.y - g.last.y) / step))
    for (let i = 0; i <= steps; i++) {
      const p = { x: g.last.x + ((to.x - g.last.x) * i) / steps, y: g.last.y + ((to.y - g.last.y) * i) / steps }
      const hit = this.itemAt(p, (item) => item.type === 'pen' && !isLocked(item) && !g.ids.has(item.id))
      if (hit) g.ids.add(hit.id)
    }
    g.last = to
    this.requestRender(true)
  }

  /** Removes the strokes erased, and the groups they leave empty; one undo step. */
  private removeStrokes(ids: Set<string>) {
    if (!ids.size) return
    const gone = [...[...ids].map((id) => this.store.get(id)!), ...this.leftEmpty(ids)]
    this.run(new RemoveItems(gone))
  }

  /** Selects the items the lasso circled whole (a group as one), and goes back to the select tool. */
  private lassoSelect(points: Point[]) {
    if (points.length < 3) return
    const area = union(points.map((p) => ({ ...p, w: 0, h: 0 })))!
    const inside = new Set(this.store.inRect(area).map((item) => this.outermost(item)))
    const taken = [...inside].filter((item) => !this.store.isHidden(item.id) && !this.store.isLayerLocked(item) && corners(item).every((p) => inPolygon(p, points)))
    this.setTool('select')
    this.select(taken.map((item) => item.id))
  }

  /** Uploads image files through the host and puts each on the board as it arrives (see {@link addImages}). */
  uploadImages(files: File[], at?: Point): void {
    if (!this.host.uploadImage || this.readOnly) return
    this.addImages(
      files.map((file) =>
        this.host.uploadImage!(file).catch((err: unknown) => {
          this.host.onImageError?.(file)
          throw err
        }),
      ),
      at,
    )
  }

  /**
   * Puts stored images (uploaded, or picked from the library) on the board as each arrives: at `at` (board units),
   * else the pointer or the view's center, at most 400 units on its longer side. One that fails is skipped; the
   * caller reports it. ponytail: no progress shown meanwhile.
   */
  addImages(images: Promise<{ id: string; name: string; width: number; height: number }>[], at?: Point): void {
    if (this.readOnly) return
    const where = at ?? this.pointer ?? this.view.toBoard({ x: this.renderer.width / 2, y: this.renderer.height / 2 })
    images.forEach((pending, i) => {
      void pending.then(
        (image) => {
          const scale = Math.min(1, IMAGE_SIDE / Math.max(image.width, image.height, 1))
          const w = Math.max(MIN_SIZE, image.width * scale)
          const h = Math.max(MIN_SIZE, image.height * scale)
          const x = where.x - w / 2 + i * PASTE_OFFSET
          const y = where.y - h / 2 + i * PASTE_OFFSET
          const item: BoardItem = { id: newId(), type: 'image', x, y, w, h, rotation: 0, z: this.store.topZ() + 1, data: { image: image.id, name: image.name } }
          const add = new AddItems([item])
          add.apply(this.store)
          const join = new PatchItems(this.joins([item.id], new Set()))
          join.apply(this.store)
          this.commit(join.patches.length ? new Batch([add, join]) : add)
          this.changed()
          this.select([item.id])
        },
        () => {},
      )
    })
  }

  /** A new item of the current tool: in the rectangle drawn, or at its own size centered on the click; then typing. */
  private create(rect: Rect | null, at: Point) {
    const definition = itemType(this.tool)
    const size = rect && rect.w >= MIN_SIZE && rect.h >= MIN_SIZE ? rect : null
    // A shape has its pack's size; one picked by key, the size its geometry was drawn for.
    const base = (definition.type === 'shape' && (this.options.size ?? shapeOf(this.options.shape)?.defaultSize)) || definition.defaultSize
    const w = size?.w ?? base.w
    // A slide keeps its 16:9 however it is dragged out.
    const h = size ? (definition.keepRatio ? (size.w * base.h) / base.w : size.h) : base.h
    const item = this.fitHeight({
      id: newId(), type: this.tool, x: size?.x ?? at.x - w / 2, y: size?.y ?? at.y - h / 2, w, h, rotation: 0, z: this.store.topZ() + 1, data: definition.create(this.options),
    })
    const add = new AddItems([item])
    add.apply(this.store)
    // A new frame takes in the free items whose center is in it; a new item joins the frame it lands in.
    // A swimlane also joins the frame it lands in.
    const container = itemType(item.type).container
    const join = new PatchItems([...(container !== 'frame' ? this.joins([item.id], new Set()) : []), ...(holdsArea(item) ? this.refill(item.id) : [])])
    join.apply(this.store)
    this.commit(join.patches.length ? new Batch([add, join]) : add)
    this.changed()
    this.tool = 'select'
    if (definition.textBox(item)) this.editText(item.id)
    else this.select([item.id])
  }

  /**
   * What a move snaps: the box around the items moving, and the boxes of the other items in view (not lines or
   * groups).
   */
  private snapTargets(originals: BoardItem[]): { box: Rect; others: Rect[] } {
    const moving = new Set(originals.map((item) => item.id))
    const box = union(originals.filter((item) => !itemType(item.type).line).map((item) => this.store.box(item.id)!)) ?? { x: 0, y: 0, w: 0, h: 0 }
    const others = this.store
      .inRect(this.view.visible(this.renderer.width, this.renderer.height))
      .filter((item) => !moving.has(item.id) && !itemType(item.type).line && itemType(item.type).container !== 'group')
      .map((item) => this.store.box(item.id)!)
    return { box, others }
  }

  /** The groups that would have no member left once these items leave them (a group needs one), up the chain. */
  private leftEmpty(leaving: Set<string>): BoardItem[] {
    const out = new Set(leaving)
    const found: BoardItem[] = []
    for (let grew = true; grew; ) {
      grew = false
      for (const group of this.store.all()) {
        if (itemType(group.type).container !== 'group' || out.has(group.id)) continue
        if (this.store.membersOf(group.id).every((m) => out.has(m.id))) {
          out.add(group.id)
          found.push(group)
          grew = true
        }
      }
    }
    return found
  }

  /** The selection and what it holds, unlocked, without groups (their box follows their members): what a move moves. */
  private moving(): BoardItem[] {
    const ids = this.selected().filter((item) => !isLocked(item)).map((item) => item.id)
    const all = [...ids.map((id) => this.store.get(id)!), ...this.store.descendants(ids)]
    // A tree node's branch goes with it.
    const seen = new Set(all.map((item) => item.id))
    for (const item of [...all])
      for (const node of this.store.branch(item.id))
        if (!seen.has(node.id)) {
          seen.add(node.id)
          all.push(node)
        }
    return all.filter((item) => !isLocked(item) && itemType(item.type).container !== 'group')
  }

  /** The selection and everything it holds, groups included: what orders as one block. */
  private block(): BoardItem[] {
    const ids = this.selected().filter((item) => !isLocked(item)).map((item) => item.id)
    return [...ids.map((id) => this.store.get(id)!), ...this.store.descendants(ids)]
  }

  /**
   * The frame joins and leaves for these items: one whose center is in a frame joins the topmost, one outside every
   * frame leaves its own. Frames, connectors and group members stay as they are; `skip` are frames that cannot take them.
   */
  private joins(ids: string[], skip: Set<string>): ItemPatch[] {
    const patches: ItemPatch[] = []
    for (const id of ids) {
      const item = this.store.get(id)
      if (!item || itemType(item.type).container === 'frame' || itemType(item.type).line) continue
      const parent = item.parent ? this.store.get(item.parent) : undefined
      if (parent && itemType(parent.type).container === 'group') continue
      // A swimlane lands only in a frame; the rest in the topmost frame or swimlane.
      const frame = this.frameAt(center(this.store.box(id)!), skip, itemType(item.type).container === 'pool')
      if (frame?.id !== item.parent) patches.push(patchOf(item, { parent: frame?.id }))
    }
    return patches
  }

  /**
   * A frame's or swimlane's members after it changed size: items whose center is in it join (free ones; for a swimlane
   * also those in a frame), members now outside leave (a swimlane's for the frame under them).
   */
  private refill(id: string): ItemPatch[] {
    const frame = this.store.get(id)
    if (!frame) return []
    const pool = itemType(frame.type).container === 'pool'
    const middle = (item: BoardItem) => center(this.store.box(item.id)!)
    const inside = (item: BoardItem) => contains(frame, { ...middle(item), w: 0, h: 0 })
    const free = (item: BoardItem) => !item.parent || (pool && itemType(this.store.get(item.parent)?.type ?? '').container === 'frame')
    const leave = this.store
      .membersOf(id)
      .filter((item) => !inside(item))
      .map((item) => patchOf(item, { parent: pool ? this.frameAt(middle(item), new Set([id]))?.id : undefined }))
    const join = this.store
      .inRect(frame)
      .filter((item) => free(item) && item.id !== id && (pool ? !holdsArea(item) : itemType(item.type).container !== 'frame') && !itemType(item.type).line && inside(item))
      .map((item) => patchOf(item, { parent: id }))
    return [...leave, ...join]
  }

  /** The topmost frame or swimlane (only frames, when `framesOnly`) whose box holds a point. */
  private frameAt(p: Point, skip: Set<string>, framesOnly = false): BoardItem | undefined {
    return this.store
      .inRect({ ...p, w: 0, h: 0 })
      .filter((item) => (framesOnly ? itemType(item.type).container === 'frame' : holdsArea(item)) && !skip.has(item.id) && contains(item, { ...p, w: 0, h: 0 }))
      .pop()
  }

  /**
   * What a click on an item picks: the outermost group around it, unless something inside that group is selected (a
   * double click went into it), which lets clicks stay among its members.
   */
  private pick(hit: BoardItem | null): BoardItem | null {
    let picked = hit
    for (let up = hit?.parent ? this.store.get(hit.parent) : undefined; up && itemType(up.type).container === 'group'; up = up.parent ? this.store.get(up.parent) : undefined) {
      if (this.selected().some((item) => item.id !== up!.id && this.isInside(item, up!.id))) return picked
      picked = up
    }
    return picked
  }

  /** The outermost group around an item, or the item. */
  private outermost(item: BoardItem): BoardItem {
    let found = item
    for (let up = item.parent ? this.store.get(item.parent) : undefined; up && itemType(up.type).container === 'group'; up = up.parent ? this.store.get(up.parent) : undefined) found = up
    return found
  }

  /** Whether an item sits in another, at any depth. */
  private isInside(item: BoardItem, id: string): boolean {
    for (let up = item.parent; up; up = this.store.get(up)?.parent) if (up === id) return true
    return false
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
    const files = imageFiles(e.clipboardData.files)
    if (files.length) return this.uploadImages(files)
    const items = deserialize(e.clipboardData.getData(CLIPBOARD_TYPE))
    if (items?.length) return this.paste(items, this.pointer)
    // Text from elsewhere becomes a sticky note.
    const text = e.clipboardData.getData('text/plain')
    if (!text.trim()) return
    const definition = itemType('sticky')
    const { w, h } = definition.defaultSize
    const at = this.pointer ?? this.view.toBoard({ x: this.renderer.width / 2, y: this.renderer.height / 2 })
    const item: BoardItem = { id: newId(), type: 'sticky', x: at.x - w / 2, y: at.y - h / 2, w, h, rotation: 0, z: this.store.topZ() + 1, data: { ...definition.create({}), text: richText(text) } }
    this.paste([savedItem(item)], null, 0)
  }

  /** Items from elsewhere (an imported diagram) centered on the view, selected, as one undo step. */
  insert(items: RawItem[]): void {
    if (this.readOnly || !items.length) return
    this.paste(items, this.view.toBoard({ x: this.renderer.width / 2, y: this.renderer.height / 2 }), 0)
  }

  /** Pastes copied items centered on `at` when given, else a little right and down of where they were; selected. */
  private paste(items: RawItem[], at: Point | null, offset = PASTE_OFFSET) {
    const box = boxOf(items)
    let dx = offset
    let dy = offset
    if (at && box) {
      dx = at.x - (box.x + box.w / 2)
      dy = at.y - (box.y + box.h / 2)
    }
    const added = pasted(items, dx, dy, this.store.topZ())
    const ids = new Set(added.map((item) => item.id))
    const roots = added.filter((item) => !ids.has(item.parent ?? '')).map((item) => item.id)
    const add = new AddItems(added)
    add.apply(this.store)
    const join = new PatchItems(this.joins(roots, new Set()))
    join.apply(this.store)
    this.commit(join.patches.length ? new Batch([add, join]) : add)
    this.changed()
    this.select(roots.filter((id) => !itemType(this.store.get(id)!.type).line || roots.length === 1))
  }

  /** A new connector from `from` to the item under `at`, or to the spot itself; then selected. */
  private connect(from: ConnectorEnd, at: Point, start: Point) {
    const target = this.targetAt(at)
    const to: ConnectorEnd = target && !('item' in from && from.item === target.id) ? { item: target.id, anchor: 'auto' } : at
    let data: ItemData = { ...itemType('connector').create(this.options), from, to }
    // Between two database tables it is a reference: the child's FK columns (added when needed) to the parent's.
    const child = 'item' in from ? this.store.get(from.item) : undefined
    const made = child?.type === 'dbtable' && target?.type === 'dbtable' && !isLocked(child) ? newReference(child, target, start, at) : null
    if (made) data = { ...data, routing: 'elbow', reference: made.reference, style: { stroke: 'gray', strokeWidth: 's' } }
    const item: BoardItem = { id: newId(), type: 'connector', x: 0, y: 0, w: 0, h: 0, rotation: 0, z: this.store.topZ() + 1, data }
    const add = new AddItems([item])
    if (made?.childData) this.run(new Batch([new PatchItems(this.fitHeights([patchOf(child!, { data: made.childData })])), add]))
    else this.run(add)
    this.tool = 'select'
    this.select([item.id])
  }

  /** The item showing quick-add dots: one selected sticky note, shape or text, not locked. */
  private dotted(): BoardItem | null {
    const [only, ...rest] = this.selected()
    if (!only || rest.length || this.tool !== 'select' || this.readOnly || isLocked(only) || !QUICK_TYPES.has(only.type)) return null
    return only
  }

  /** Where an item's quick-add dot on one side is on screen: just outside the side's middle. */
  private dot(item: BoardItem, side: Side): Point {
    const { point, dir } = sidePort(item, side)
    const away = DOT_OFFSET / this.view.zoom
    return this.view.toScreen({ x: point.x + dir!.x * away, y: point.y + dir!.y * away })
  }

  private dotAt(screen: Point): { item: string; side: Side } | null {
    const item = this.dotted()
    const side = item && SIDES.find((s) => {
      const at = this.dot(item, s)
      return Math.hypot(at.x - screen.x, at.y - screen.y) <= DOT_HIT
    })
    return item && side ? { item: item.id, side } : null
  }

  /**
   * Quick add: a copy of the item (its type, size and style, no text) on one side, past the items in the way, joined
   * to it by a connector; then its text is edited. One undo step.
   */
  private quickAdd(id: string, side: Side) {
    const source = this.store.get(id)
    if (!source) return
    const dir = { top: { x: 0, y: -1 }, right: { x: 1, y: 0 }, bottom: { x: 0, y: 1 }, left: { x: -1, y: 0 } }[side]
    const step = (side === 'left' || side === 'right' ? source.w : source.h) + QUICK_GAP
    let at = { x: source.x, y: source.y }
    for (let i = 1; i <= QUICK_TRIES; i++) {
      at = { x: source.x + dir.x * step * i, y: source.y + dir.y * step * i }
      const inside = { x: at.x + 1, y: at.y + 1, w: source.w - 2, h: source.h - 2 }
      const blocked = this.store.inRect(inside).some((other) => !itemType(other.type).line && !itemType(other.type).container)
      if (!blocked) break
    }
    const z = this.store.topZ()
    const copy: BoardItem = { ...source, id: newId(), ...at, z: z + 1, data: { ...source.data, [textKeyOf(source)]: [] } }
    // The copy joins a frame by where it lands, and starts no tree, link or lock of its own.
    for (const key of ['parent', 'tree', 'link', 'locked'] as const) delete copy[key]
    const connector: BoardItem = {
      id: newId(), type: 'connector', x: 0, y: 0, w: 0, h: 0, rotation: 0, z: z + 2,
      data: { ...itemType('connector').create({}), from: { item: source.id, anchor: side }, to: { item: copy.id, anchor: OPPOSITE[side] } },
    }
    const add = new AddItems([copy, connector])
    add.apply(this.store)
    const join = new PatchItems(this.joins([copy.id], new Set()))
    join.apply(this.store)
    this.commit(join.patches.length ? new Batch([add, join]) : add)
    this.changed()
    this.editText(copy.id)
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

  private editText(id: string, slot: string | null = null) {
    const item = this.store.get(id)
    if (!item) return
    this.slot = slot
    this.select([id])
    this.host.onEditText(item)
  }

  /** The item with its height following its text, when its type wants that. */
  private fitHeight(item: BoardItem): BoardItem {
    const type = itemType(item.type)
    if (!type.autoHeight) return item
    const h = type.fitHeight ? type.fitHeight(item, this.textFit()) : textHeight(item, this.renderer.layout, this.renderer.measure, this.host.fontFamily)
    return h === item.h ? item : { ...item, h }
  }

  private textFit(): TextFit {
    return { layout: this.renderer.layout, measure: this.renderer.measure, family: this.host.fontFamily }
  }

  /** The text part of an item under a board point: the slot it is in, or the nearest. */
  private slotAt(item: BoardItem, p: Point): string | null {
    const slots = itemType(item.type).slots?.(item, this.textFit()) ?? []
    const local = toLocal(item, p)
    const away = ({ box }: TextSlot) => Math.hypot(Math.max(box.x - local.x, 0, local.x - box.x - box.w), Math.max(box.y - local.y, 0, local.y - box.y - box.h))
    return slots.length ? slots.reduce((a, b) => (away(b) < away(a) ? b : a)).key : null
  }

  /** The title of an item under a board point. */
  private titleAt(item: BoardItem, p: Point): string | null {
    const local = toLocal(item, p)
    return itemType(item.type).titles?.(item).find(({ box }) => contains(box, { ...local, w: 0, h: 0 }))?.key ?? null
  }

  /** The line a drag moves under a board point, on the topmost item that has them. */
  private dividerAt(p: Point): { item: BoardItem; index: number } | null {
    const tolerance = 5 / this.view.zoom
    const near = this.store.inRect({ x: p.x - tolerance, y: p.y - tolerance, w: tolerance * 2, h: tolerance * 2 })
    for (let i = near.length - 1; i >= 0; i--) {
      const divider = itemType(near[i].type).divider
      const usable = divider && !isLocked(near[i]) && (!divider.selectedOnly || (this.selection.size === 1 && this.selection.has(near[i].id)))
      const index = usable ? divider.at(near[i], toLocal(near[i], p), tolerance, this.textFit()) : null
      if (index !== null) return { item: near[i], index }
    }
    return null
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
    command.apply(this.store)
    this.commit(command)
    this.changed()
  }

  /**
   * Records a command already applied, with what it made follow (one undo step): the moves the trees take, and the
   * references that lost columns.
   */
  private commit(command: Command): void {
    const follow: Command[] = []
    const { patches, removed } = brokenReferences(this.store.all(), (id) => this.store.get(id))
    if (patches.length) follow.push(new PatchItems(patches))
    if (removed.length) follow.push(new RemoveItems(removed))
    follow.forEach((c) => c.apply(this.store))
    const moves = treeMoves(this.store)
    if (moves.length) {
      const layout = new PatchItems(moves)
      layout.apply(this.store)
      follow.push(layout)
    }
    this.history.record(follow.length ? new Batch([command, ...follow]) : command)
  }

  /** After a command, undo or redo: drop ids that left the board, redraw, tell the host. */
  private changed() {
    for (const id of this.selection) if (!this.store.has(id)) this.selection.delete(id)
    if (this.found && !this.store.has(this.found)) this.found = null
    this.requestRender(true)
    this.minimap?.invalidate()
    this.emitState()
    this.host.onChange(this.getDocument())
  }

  private viewChanged() {
    this.requestRender(true)
    this.minimap?.invalidate()
    this.emitState()
  }

  private selected(): BoardItem[] {
    return [...this.selection].map((id) => this.store.get(id)).filter((item): item is BoardItem => !!item)
  }

  /** The topmost item under a board point (of those `which` takes), with a few screen pixels of tolerance. */
  private itemAt(p: Point, which: (item: BoardItem) => boolean = () => true): BoardItem | null {
    const tolerance = 4 / this.view.zoom
    // A frame's title band sits outside its box.
    const titled = this.store.all().filter((item) => itemType(item.type).container === 'frame' && which(item) && contains(titleRect(item, this.view.zoom), { ...p, w: 0, h: 0 }))
    if (titled.length) return titled[titled.length - 1]
    const near = this.store.inRect({ x: p.x - tolerance, y: p.y - tolerance, w: tolerance * 2, h: tolerance * 2 })
    for (let i = near.length - 1; i >= 0; i--) {
      if (which(near[i]) && !this.store.isHidden(near[i].id) && !this.store.isLayerLocked(near[i]) && itemType(near[i].type).hitTest(near[i], toLocal(near[i], p), tolerance)) return near[i]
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
    else if (this.spaceDown || this.readOnly) cursor = 'grab'
    else if (this.tool !== 'select') cursor = 'crosshair'
    else if (screen) {
      const [only, ...rest] = this.selected()
      const handle = only && !rest.length && !isLocked(only) ? this.handleAt(only, screen) : null
      const line = handle ? null : this.dividerAt(this.view.toBoard(screen))
      if (handle) cursor = CURSORS[handle]
      else if (this.dotAt(screen) || this.linkAt(screen)) cursor = 'pointer'
      else if (line) cursor = itemType(line.item.type).divider!.cursor(line.item, line.index)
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
    // The strokes being erased are left out until the eraser lets go.
    const hidden = new Set(g?.kind === 'erase' ? g.ids : live.map((item) => item.id))
    const key = [...hidden].join()
    if (this.sceneDirty || this.hiddenKey !== key) {
      this.renderer.drawScene(this.store, this.view, hidden, this.board)
      this.hiddenKey = key
      this.sceneDirty = false
    }
    const selected = this.selected()
    this.renderer.drawOverlay(this.view, {
      live: g?.kind === 'draw' ? [penItem({ id: '', z: 0 }, this.penStyle(), g.points, this.pen.mode === 'highlighter')] : live,
      selected,
      handles: !g && selected.length === 1 && !isLocked(selected[0]),
      hover: g ? null : this.hover,
      marquee: g?.kind === 'marquee' || g?.kind === 'create' ? g.rect : null,
      sizing: g?.kind === 'resize' ? (this.store.get(g.original.id) ?? null) : null,
      drawing: g?.kind === 'connect' ? [this.connectStart(g.from, g.start), g.end] : g?.kind === 'lasso' ? [...g.points, g.points[0]] : null,
      found: this.found ? (this.store.get(this.found) ?? null) : null,
      guides: this.guides,
      dots: !g && !this.renderer.editing ? this.dotPoints() : [],
      links: g?.kind === 'move' ? [] : this.linkMarks().map(({ at }) => at),
    })
  }

  private dotPoints(): Point[] {
    const item = this.dotted()
    return item ? SIDES.map((side) => this.dot(item, side)) : []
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
      style: this.selectionStyle(),
      locked: this.selected().some(isLocked),
      hasGroup: this.selected().some((item) => itemType(item.type).container === 'group'),
      zoom: this.view.zoom,
      canUndo: this.history.canUndo,
      canRedo: this.history.canRedo,
      busy: !!this.gesture && this.gesture.kind !== 'pan',
      canPasteStyle: !!this.copiedStyle,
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

/** Whether a point is inside a closed polygon (even-odd rule). */
function inPolygon(p: Point, polygon: Point[]): boolean {
  let inside = false
  for (let i = 0, j = polygon.length - 1; i < polygon.length; j = i++) {
    const a = polygon[i]
    const b = polygon[j]
    if (a.y > p.y !== b.y > p.y && p.x < ((b.x - a.x) * (p.y - a.y)) / (b.y - a.y) + a.x) inside = !inside
  }
  return inside
}

/** Case and accents left out, for find. */
const folded = (text: string): string => text.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase()

/** The longest side a new image takes on the board, in board units. */
const IMAGE_SIDE = 400

/** The image files among dropped or pasted ones. */
const imageFiles = (files: FileList | undefined): File[] => [...(files ?? [])].filter((file) => file.type.startsWith('image/'))
