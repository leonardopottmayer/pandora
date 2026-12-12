import type { Point, Rect } from './geometry'
import type { EngineHost } from './host'
import type { BoardItem, ItemData, RawItem } from './model'
import { richText, type RichText } from './text'
import type { Measure, TextLayoutCache } from './textLayout'

/** What placing an item can read of the board. */
export interface PlaceContext {
  get(id: string): BoardItem | undefined
  membersOf(id: string): BoardItem[]
}

/** What a type's drawing gets: the context is already in the item's frame ((0, 0) its top-left corner). */
export interface DrawEnv {
  ctx: CanvasRenderingContext2D
  host: EngineHost
  zoom: number
  /** Zoomed far out: draw cheap (text as bars, no shadows). */
  lod: boolean
  layout: TextLayoutCache
  measure: Measure
  /** The board's decoded images; absent where nothing loads them (an image draws as a grey box). */
  images?: ImageSource
  /** Each database table's foreign key columns, by table id (from the connectors' references). */
  foreignKeys?: Map<string, Set<string>>
  /** With line jumps on: the connectors drawn before this one, which it hops over where it crosses them. */
  under?: (item: BoardItem) => BoardItem[]
}

/** Where an image item finds its bitmap: null while it loads, `broken` when it cannot. */
export interface ImageSource {
  /** `onScreen` is how many device pixels its longer side takes. */
  get(id: string, onScreen: number): CanvasImageSource | null | 'broken'
}

/** What the tool placing an item was set to: the shape and its catalog size and colors. */
export interface ToolOptions {
  shape?: string
  /** The icon the icon tool places (`lucide.cloud`). */
  icon?: string
  size?: { w: number; h: number }
  style?: { fill?: string; stroke?: string }
}

/** What laying text out needs. */
export interface TextFit {
  layout: TextLayoutCache
  measure: Measure
  family: string
}

/** A text part of an item: its key and its box in the item's frame. */
export interface TextSlot {
  key: string
  box: Rect
}

export type TitleWay = 'enter' | 'tab' | 'back'

/** One item type. The engine only goes through these; it never names a type. */
export interface ItemTypeDefinition {
  type: string
  defaultSize: { w: number; h: number }
  /** The type's own fields for a new item, its `data`; `options` are the tool's (the shape picked). */
  create(options: ToolOptions): ItemData
  draw(item: BoardItem, env: DrawEnv): void
  /** Whether a point in the item's frame touches it. */
  hitTest(item: BoardItem, local: Point, tolerance: number): boolean
  /** Where its text goes, in the item's frame; null when it holds none. */
  textBox(item: BoardItem): Rect | null
  /** Its height follows its text (free text): the engine sets it after edits and resizes. */
  autoHeight?: boolean
  /**
   * It has no box of its own (a connector): the document leaves out x, y, w, h and rotation, and the store asks
   * `place` for them from the items it attaches to, every time one of those changes.
   */
  place?(item: BoardItem, board: PlaceContext): BoardItem
  /** The items it attaches to: it is placed again when they change, and goes when they go. */
  attachedTo?(item: BoardItem): string[]
  /** Its new fields when copied: ends attached to items left behind (`id` gives null) or given new ids. */
  relink?(item: BoardItem, id: (old: string) => string | null): Partial<BoardItem>
  /**
   * The style fields it takes, as the document validates them; the selection bar offers these. `routing` is the one
   * kept in `data`, not in `data.style`. Two take no field but widen one: `noFill` (the fill may be `none`) and
   * `fontAuto` (the font size may be `auto`).
   */
  styles?: string[]
  /** The style fields this item takes, when they depend on it (a logo has a fill, a general icon a stroke). */
  stylesFor?(item: BoardItem): string[]
  /** Its sides keep their proportion when resized (an icon, an image). */
  keepRatio?: boolean
  /**
   * It holds items that name it as `parent`: a frame (an area, drawn under the rest), a pool (a swimlane: drawn over
   * frames, under the rest; it sits in a frame) or a group (picked as one).
   */
  container?: 'frame' | 'pool' | 'group'
  /** It is never turned: no rotate handle. */
  fixedRotation?: boolean
  /** Its fields after a move by (dx, dy), when moving is more than changing x and y (a connector's free ends). */
  translate?(item: BoardItem, dx: number, dy: number): Partial<BoardItem>
  /** Its line, in board units, for a type drawn as one (a connector): the selection follows it and its ends get handles. */
  line?(item: BoardItem): Point[]
  /** Where its text is kept, when not in `data.text`: a connector's `label`, a flipped card's `back`. */
  textKey?: string | ((item: BoardItem) => string)
  /** Its text is kept as a plain string (a code block's `code`), edited as rich text without marks. */
  plainText?: boolean
  /** The height it needs, for an `autoHeight` type not laid out as text (a code block's lines, a grid's rows). */
  fitHeight?(item: BoardItem, fit: TextFit): number
  /** Its text parts besides `data.text` (a grid's cells), in the item's frame; a double-click edits the one under it. */
  slots?(item: BoardItem, fit: TextFit): TextSlot[]
  slotText?(item: BoardItem, key: string): RichText | undefined
  withSlotText?(item: BoardItem, key: string, text: RichText): ItemData
  /** Its one-line titles (a swimlane's pool and lanes, a grid's title), in the item's frame, edited in a plain input. */
  titles?(item: BoardItem): TextSlot[]
  titleText?(item: BoardItem, key: string): string
  withTitle?(item: BoardItem, key: string, title: string): ItemData
  /** The title Enter or Tab (`back`: Shift+Tab) moves to after one, with the data that makes it (a new column); null ends. */
  nextTitle?(item: BoardItem, key: string, way: TitleWay): { key: string; data?: ItemData } | null
  /** Lines or parts a drag moves (a grid's columns, a records item's cards): the one at a point, its cursor, the data it moves to. */
  divider?: {
    at(item: BoardItem, local: Point, tolerance: number, fit: TextFit): number | null
    cursor(item: BoardItem, index: number): string
    /** The data with the line moved to `local`; `start` is where the drag began, in the item's frame. */
    move(item: BoardItem, index: number, local: Point, start: Point, fit: TextFit): ItemData
    /** Only on the item when it is the one selected (a records item's cards): elsewhere a drag moves the item. */
    selectedOnly?: boolean
  }
  /** Changes the selection bar's buttons make, by key (a grid's rows, a swimlane's lanes); the key is in `styles`. */
  commands?: Record<string, (item: BoardItem, value: unknown) => ItemData>
  /** A click on the item that changes it at once (a document's to-do box): its new data, or null to select as usual. */
  click?(item: BoardItem, local: Point, fit: TextFit): ItemData | null
  /** The item as its text is laid out and edited: `data.text` and the text's style (a connector's label, small). */
  asText?(item: BoardItem): BoardItem
}

/** An item as the document keeps it: a placed item's box is the engine's, never saved. */
export function savedItem(item: BoardItem): RawItem {
  const raw: RawItem = { ...item }
  if (itemType(item.type).place) for (const key of ['x', 'y', 'w', 'h', 'rotation']) delete raw[key]
  return raw
}

/** The style fields an item takes. */
export const stylesOf = (item: BoardItem): string[] => {
  const definition = itemType(item.type)
  return definition.stylesFor?.(item) ?? definition.styles ?? []
}

/** Frames are drawn, hit and ordered under everything else. */
export const layerOf = (item: BoardItem): number => {
  const container = itemType(item.type).container
  return container === 'frame' ? 0 : container === 'pool' ? 1 : 2
}

/** Frames and pools hold the items in their area. */
export const holdsArea = (item: BoardItem): boolean => {
  const container = itemType(item.type).container
  return container === 'frame' || container === 'pool'
}

/** Where an item's text is kept. */
export const textKeyOf = (item: BoardItem): string => {
  const key = itemType(item.type).textKey
  return typeof key === 'function' ? key(item) : (key ?? 'text')
}

/** An item's text as the editor takes it. */
export const editedText = (item: BoardItem): RichText | undefined => {
  const value = item.data[textKeyOf(item)]
  return itemType(item.type).plainText ? richText(typeof value === 'string' ? value : '') : (value as RichText | undefined)
}

/** The item as its text is laid out: its type's view of it, or itself. */
export const textItem = (item: BoardItem): BoardItem => itemType(item.type).asText?.(item) ?? item

const itemTypes = new Map<string, ItemTypeDefinition>()
let fallback: ItemTypeDefinition | null = null

export function registerItemType(definition: ItemTypeDefinition): void {
  itemTypes.set(definition.type, definition)
}

/** The definition that draws items of a type nobody registered (kept and saved untouched). */
export function registerFallbackType(definition: ItemTypeDefinition): void {
  fallback = definition
}

export function itemType(type: string): ItemTypeDefinition {
  const definition = itemTypes.get(type) ?? fallback
  if (!definition) throw new Error('No fallback item type registered')
  return definition
}

export const isKnownType = (type: string): boolean => itemTypes.has(type)

/** A side of an item a connector attaches to. */
export type Side = 'top' | 'right' | 'bottom' | 'left'

/** One shape of a pack: its outline, its inside and where its text goes, for any size. The pack's catalog gives its name, size and colors. */
export interface ShapeDefinition {
  /** `pack.key`, as the document names it (`basic.rectangle`). */
  name: string
  library: string
  outline(path: CanvasPath, w: number, h: number): void
  contains(w: number, h: number, x: number, y: number): boolean
  textBox(w: number, h: number): Rect
  /** Where connectors attach on each side; the middle of each side of the box when left out. */
  anchors?(w: number, h: number): Record<Side, Point>
  /** Its size and colors when the pack's catalog is not loaded (the icons in the bar); kept equal to the catalog. */
  defaultSize?: { w: number; h: number }
  style?: { fill?: string; stroke?: string }
  /** Its outline is only a line, never filled (an annotation's bracket, a stick figure). */
  open?: boolean
  /** Its outline is dashed unless the item picks a dash (a BPMN group). */
  dashed?: boolean
  /**
   * Its compartments besides the main text (a UML class's attributes and methods), each with its own text in
   * `data.sections[key]`.
   */
  sections?: ShapeSection[]
  /**
   * Lines and marks inside it, after the outline, in the shape's stroke color; `family` is the board's font, `lines`
   * counts each section's lines (compartments share the height by them).
   */
  decorate?(ctx: CanvasRenderingContext2D, w: number, h: number, family: string, lines?: Record<string, number>): void
  /** The shape a new child of it takes in a tree; its own when left out. */
  child?: string
}

const shapes = new Map<string, ShapeDefinition>()

export function registerShape(definition: ShapeDefinition): void {
  shapes.set(definition.name, definition)
}

/** A shape's compartment: its key and its box for a size, given each section's line count. */
export interface ShapeSection {
  key: string
  box(w: number, h: number, lines?: Record<string, number>): Rect
}

export const shapeOf = (name: unknown): ShapeDefinition | undefined => (typeof name === 'string' ? shapes.get(name) : undefined)
