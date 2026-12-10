import type { Rect } from './geometry'
import type { BoardDocument, BoardItem } from './model'

import type { Bitmap, ImageSize } from './images'

export type ToolName = 'select' | 'sticky' | 'text' | 'shape' | 'connector' | 'frame' | 'swimlane' | 'pen' | 'eraser' | 'icon' | 'code' | 'grid' | 'card'

/** An image the host uploaded (spec Q5). */
export interface UploadedImage {
  id: string
  name: string
  width: number
  height: number
}

/** What the page shows around the board: it changes when the engine says so, never by polling. */
export interface EngineState {
  tool: ToolName
  /** The shape the shape tool draws. */
  shape: string
  /** What the pen draws with. */
  pen: { stroke: string; strokeWidth: string }
  selection: string[]
  /** The selection's box on screen (CSS pixels, relative to the container), for the style panel. */
  selectionRect: Rect | null
  zoom: number
  canUndo: boolean
  canRedo: boolean
  /** True while dragging, resizing or rotating: panels hide. */
  busy: boolean
  /** Every selected item is locked (W1 D2). */
  locked: boolean
  /** A style was copied (W1), so it can be pasted. */
  canPasteStyle: boolean
  /** An item link was followed (W5 D2): Back returns to the view before it. */
  canGoBack: boolean
  /** "Link to item…" waits for a click on the target. */
  linking: boolean
  /** The layer new items go to (W5 D3). */
  activeLayer: string
}

/**
 * Everything the engine needs from outside (spec §5). Pandora is one host; a standalone product would be another.
 * The engine imports nothing else from the app.
 */
export interface EngineHost {
  /**
   * A palette name (`yellow`), a hex, or a role: `canvas`, `grid`, `ink` (text on light fills), `inkOnDark` (text on
   * dark fills), `link` and `linkOnDark`, `selection`, `muted`. Palette colors come back as `#rrggbb`, so the engine can pick the ink.
   */
  color(name: string): string
  fontFamily: string
  /** The document changed (after every command, undo or redo). */
  onChange(document: BoardDocument): void
  onStateChange(state: EngineState): void
  /**
   * The user asked to edit an item's text, its main one or a section (`slot`, spec Q7 D1): the host opens its editor
   * over {@link Engine.editorFrame}.
   */
  onEditText(item: BoardItem, slot: string): void
  /** Opens a link the user Ctrl/Cmd-clicked (only http, https and mailto reach it). */
  openLink(href: string): void
  /**
   * The user asked to rename a frame or a swimlane, or one of its lanes (`lane`, its index): the host opens an input
   * over {@link Engine.titleFrame}.
   */
  onEditTitle(item: BoardItem, lane?: number): void
  /** The user pressed `?`: the host shows the shortcuts. */
  onShortcuts(): void
  /** The user pressed Ctrl+F on the board (W5 D1): the host opens its find bar. */
  onFind(): void
  /** An item link names an item no longer on the board, or on a hidden layer (W5 D2): the host says so. */
  onMissingItem(): void
  /** A short text the engine shows (a tooltip), by key: `linkToItem`. */
  text(key: 'linkToItem'): string
  /** An uploaded image's preview or original, decoded; the engine never fetches. */
  image(id: string, size: ImageSize): Promise<Bitmap>
  /**
   * Uploads an image file the user pasted, dropped or picked, telling its progress (0 to 1); null when it failed (the
   * host says why).
   */
  uploadImage(file: File, onProgress: (fraction: number) => void): Promise<UploadedImage | null>
}
