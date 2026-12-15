import type { Rect } from './geometry'
import type { BoardDocument, BoardItem } from './model'

export type ToolName = 'select' | 'sticky' | 'text' | 'shape' | 'connector' | 'frame' | 'pen' | 'icon' | 'code' | 'card' | 'grid' | 'swimlane' | 'dbtable' | 'sequence' | 'chart' | 'records' | 'doc' | 'slide' | 'journey' | 'storymap'

/** What the page shows around the board: it changes when the engine says so, never by polling. */
export interface EngineState {
  tool: ToolName
  /** The shape the shape tool places. */
  shape: string
  selection: string[]
  /** The selection's box on screen (CSS pixels, relative to the container). */
  selectionRect: Rect | null
  /** The style fields every selected item takes and the first one's values (the selection bar). */
  style: { keys: string[]; values: Record<string, unknown> }
  /** Some of the selection is locked; some of it is a group. */
  locked: boolean
  hasGroup: boolean
  zoom: number
  canUndo: boolean
  canRedo: boolean
  /** True while dragging, resizing or rotating. */
  busy: boolean
  /** A style was copied (Ctrl+Alt+C) and can be pasted. */
  canPasteStyle: boolean
}

/** Everything the engine needs from outside. The engine imports nothing else from the app. */
export interface EngineHost {
  /**
   * A palette name (`yellow`), a hex, or a role: `canvas`, `grid`, `ink` (text on light fills), `inkOnDark` (text on
   * dark fills), `link`, `linkOnDark`, `selection`, `muted`. Palette colors come back as `#rrggbb`.
   */
  color(name: string): string
  fontFamily: string
  /** The document changed (after every command, undo or redo). */
  onChange(document: BoardDocument): void
  onStateChange(state: EngineState): void
  /** The user asked to edit an item's text: the host opens its editor over {@link Engine.editorFrame}. */
  onEditText(item: BoardItem): void
  /** The user asked to rename a frame or one of an item's titles: the host opens an input over {@link Engine.titleFrame}. */
  /** `key` names which of its type's titles (a swimlane's lane); null is a frame's title. */
  onEditTitle(item: BoardItem, key: string | null): void
  /** Ctrl+F and ? on the board: the host opens its find bar or its shortcuts list (an editor's host only). */
  onFind?(): void
  onShortcuts?(): void
  /** An image's bitmap, the preview (the library thumbnail, at most 400 px a side) or the original; without it images draw as grey boxes. */
  loadImage?(id: string, size: 'preview' | 'original'): Promise<ImageBitmap>
  /** Uploads an image file; without it images cannot be added. */
  uploadImage?(file: File): Promise<{ id: string; name: string; width: number; height: number }>
  /** An image file could not be uploaded. */
  onImageError?(file: File): void
}
