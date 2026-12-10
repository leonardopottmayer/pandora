import type { Point, Rect } from './geometry'
import type { EngineHost } from './host'
import type { ImageCache } from './images'
import type { BoardItem, RichText } from './model'
import type { Measure, TextLayoutCache } from './textLayout'

/** What a type's drawing gets: the context is already in the item's frame ((0, 0) its top-left corner). */
export interface DrawEnv {
  ctx: CanvasRenderingContext2D
  host: EngineHost
  zoom: number
  /** Device pixels per CSS pixel. */
  dpr: number
  /** Decoded images, by id (spec Q5): the board's cache, or the ones an export loaded. */
  images: Pick<ImageCache, 'get'>
  /** Zoomed far out: draw cheap (text as bars, no shadows). */
  lod: boolean
  layout: TextLayoutCache
  measure: Measure
  /** With line jumps on (W2 D4): the connectors under a connector that it may cross. */
  under?: (item: BoardItem) => BoardItem[]
  /** Tree branch lines to draw just before an item (W3). */
  branches?: (item: BoardItem) => BoardItem[]
}

export type StyleKey =
  | 'fill' | 'fillOpacity' | 'stroke' | 'fontSize' | 'font' | 'align' | 'valign' | 'routing' | 'strokeWidth' | 'dash' | 'startArrow' | 'endArrow'
  // W6: a flip card's back, a code block's language, line numbers and theme, a grid's header row.
  | 'backFill' | 'language' | 'lineNumbers' | 'codeTheme' | 'header'

/** What laying text out needs, for a type whose parts are sized by their text (a grid's rows, W6). */
export interface TextFit {
  layout: TextLayoutCache
  measure: Measure
  family: string
}

/** A side of an item a connector attaches to. */
export type Side = 'top' | 'right' | 'bottom' | 'left'

/** One item type (spec §5). The core only goes through these; it never names a type. */
export interface ItemTypeDefinition {
  type: string
  defaultSize: { w: number; h: number }
  /** The type's own fields for a new item; the engine adds id, position, size, rotation and z. */
  create(options: { shape?: string; icon?: string }): Record<string, unknown>
  draw(item: BoardItem, env: DrawEnv): void
  /** Whether a point in the item's frame touches it. */
  hitTest(item: BoardItem, local: Point, tolerance: number): boolean
  /** Where its text goes, in the item's frame; null when it holds none. */
  textBox(item: BoardItem): Rect | null
  /** What the style panel offers for it. */
  styles: StyleKey[]
  /** What it offers for this item, when that depends on the item (a logo's fill, an icon's stroke, W4). */
  stylesFor?(item: BoardItem): StyleKey[]
  /** Connectors attach to it (spec Q3). */
  connectable?: boolean
  /** Its height follows its text (a free text item, W1 D1): the engine sets it after edits and resizes. */
  autoHeight?: boolean
  /** The height it needs, for an `autoHeight` type that is not a free text (a grid, a code block, W6). */
  fitHeight?(item: BoardItem, fit: TextFit): number
  /** The field its text lives in; `text` when left out (a connector's is `label`). */
  textKey?: string
  /**
   * Its text parts besides the main one (a shape's sections, spec Q7 D1), in the item's frame: each stored in
   * `sections[key]`, laid out from the top of its box.
   */
  sections?(item: BoardItem, fit?: TextFit): TextSlot[]
  /** A slot's text, for a type that keeps it elsewhere than `sections` (a grid's cells, a card's back, W6). */
  slotText?(item: BoardItem, key: string): RichText | undefined
  /** The fields that set a slot's text, with {@link slotText}. */
  withSlotText?(item: BoardItem, key: string, text: RichText): Partial<BoardItem>
  /**
   * Lines inside it a drag moves (a swimlane's lanes, a grid's columns): the one under a point of its frame, its
   * cursor, and the fields after moving line `index` to that point.
   */
  divider?: {
    at(item: BoardItem, local: Point, tolerance: number): number | null
    cursor(item: BoardItem): 'col-resize' | 'row-resize'
    move(item: BoardItem, index: number, local: Point): Partial<BoardItem>
  }
  /** A button drawn on it (a flip card's turn button, W6): whether a point of its frame is on it at a zoom, and what a click changes. */
  button?: {
    at(item: BoardItem, local: Point, zoom: number): boolean
    press(item: BoardItem): Partial<BoardItem>
  }
  /**
   * For a type with no place of its own (a connector): the item with its box (x, y, w, h, rotation 0) computed from
   * the items it hangs on. The store calls it whenever the item or those items change; the box is never saved.
   */
  place?(item: BoardItem, find: (id: string) => BoardItem | undefined): BoardItem
  /** The ids of the items it hangs on, for {@link place}. */
  attachedTo?(item: BoardItem): string[]
  /** Its two ends in board units, shown as handles instead of the resize and rotate ones. */
  ends?(item: BoardItem): [Point, Point]
  /** The line to draw when it is selected or hovered, in board units, instead of its box. */
  outline?(item: BoardItem): Point[]
  /** The fields that move it by (dx, dy); its x and y when left out. */
  translate?(item: BoardItem, dx: number, dy: number): Partial<BoardItem>
  /**
   * It holds other items, which name it as their `parent` (spec Q4): a frame (a titled box of its own) or a group (no
   * box of its own: the store makes it the box around its members).
   */
  container?: 'frame' | 'pool' | 'group'
  /** Its drawing layer, bottom first: frames 0, swimlanes 1, every other type 2 (the default), whatever their z. */
  layer?: number
  /** Resizing by a corner keeps its proportions, unless Shift is held (an image). */
  keepRatio?: boolean
  /** It cannot be rotated (no rotate handle). */
  fixedRotation?: boolean
  /**
   * Its links to other items, for a copy (spec Q4): `id` gives a linked item's new id, or null when it was not copied.
   * A connector re-points its ends, and frees an end whose item stayed behind where it was.
   */
  relink?(item: BoardItem, id: (old: string) => string | null): Partial<BoardItem>
}

/** A text part of an item besides its main text: its key in `sections` and its box in the item's frame. */
export interface TextSlot {
  key: string
  box: Rect
}

/** The main text's slot: `text` (or the type's text key), centered in its box. */
export const MAIN_SLOT = 'text'

/** A shape's section (spec Q7 D1): its key and where it goes for a size. */
export interface ShapeSection {
  key: string
  /** Its box for a size; `lines` counts each section's lines, for compartments that share the height by content. */
  box(w: number, h: number, lines?: Record<string, number>): Rect
}

/** One shape of a library (spec §4): its outline, its inside and where its text goes, for any size. */
export interface ShapeDefinition {
  name: string
  library: string
  outline(path: CanvasPath, w: number, h: number): void
  contains(w: number, h: number, x: number, y: number): boolean
  textBox(w: number, h: number): Rect
  /** Where connectors attach on each side; the middle of each side of the box when left out. */
  anchors?(w: number, h: number): Record<Side, Point>
  /** Its size when placed with a click; the shape type's when left out. Kept equal to the backend's catalog. */
  defaultSize?: { w: number; h: number }
  /** Its fill and stroke when placed; white and gray when left out. Kept equal to the backend's catalog. */
  style?: { fill?: string; stroke?: string }
  /** Its outline is only a line, never filled (an annotation's bracket, a subtopic's underline, a stick figure). */
  open?: boolean
  /** Its outline is dashed (a vacancy, a BPMN group). */
  dashed?: boolean
  /**
   * Lines and marks inside it (a BPMN marker, a UML compartment line), after the outline: the context's stroke and
   * fill are the shape's stroke color; `family` is the board's font, for a word drawn as a mark («interface»); `lines`
   * counts each section's lines, for compartment lines that follow them.
   */
  decorate?(ctx: CanvasRenderingContext2D, w: number, h: number, family: string, lines?: Record<string, number>): void
  /** Its text parts besides the main one (spec Q7 D1). */
  sections?: ShapeSection[]
  /** The shape a new child of it takes in a tree (W3); its own when left out. Kept equal to the backend's catalog. */
  child?: string
}

const itemTypes = new Map<string, ItemTypeDefinition>()
const shapes = new Map<string, ShapeDefinition>()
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

/**
 * Whether items of the type have no place of their own: their box is computed (see {@link ItemTypeDefinition.place}),
 * or made from their members (a group).
 */
export const isPlaced = (type: string): boolean => {
  const definition = itemTypes.get(type)
  return !!definition?.place || definition?.container === 'group'
}

/** The frame or group an item is in. */
export const parentOf = (item: BoardItem): string | undefined => (typeof item.parent === 'string' ? item.parent : undefined)

/** What the style panel offers for an item. */
export const stylesOf = (item: BoardItem): StyleKey[] => {
  const definition = itemType(item.type)
  return definition.stylesFor?.(item) ?? definition.styles
}

/** The text of an item's slot: its main text, a section, or wherever its type keeps it (W6). */
export function slotTextOf(item: BoardItem, slot: string): RichText | undefined {
  if (slot === MAIN_SLOT) return item[textKeyOf(item)] as RichText | undefined
  const definition = itemType(item.type)
  if (definition.slotText) return definition.slotText(item, slot)
  return (item.sections as Record<string, RichText> | undefined)?.[slot]
}

/** The fields that set an item's slot text; an empty section goes away. */
export function withSlotText(item: BoardItem, slot: string, text: RichText): Partial<BoardItem> {
  if (slot === MAIN_SLOT) return { [textKeyOf(item)]: text }
  const definition = itemType(item.type)
  if (definition.withSlotText) return definition.withSlotText(item, slot, text)
  const sections = { ...(item.sections as Record<string, RichText> | undefined) }
  if (text.length) sections[slot] = text
  else delete sections[slot]
  return { sections: Object.keys(sections).length ? sections : undefined }
}

/** The field an item's text lives in. */
export const textKeyOf = (item: BoardItem): string => itemType(item.type).textKey ?? 'text'

export function registerShape(definition: ShapeDefinition): void {
  shapes.set(definition.name, definition)
}

export const shapeOf = (name: unknown): ShapeDefinition | undefined =>
  typeof name === 'string' ? shapes.get(name) : undefined

export const shapesOf = (library: string): ShapeDefinition[] => [...shapes.values()].filter((s) => s.library === library)

/** The libraries, in the order their shapes were registered. */
export const shapeLibraries = (): string[] => [...new Set([...shapes.values()].map((s) => s.library))]
