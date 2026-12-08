import type { Rect } from './geometry'
import type { BoardDocument, BoardItem } from './model'

export type ToolName = 'select' | 'sticky' | 'shape'

/** What the page shows around the board: it changes when the engine says so, never by polling. */
export interface EngineState {
  tool: ToolName
  /** The shape the shape tool draws. */
  shape: string
  selection: string[]
  /** The selection's box on screen (CSS pixels, relative to the container), for the style panel. */
  selectionRect: Rect | null
  zoom: number
  canUndo: boolean
  canRedo: boolean
  /** True while dragging, resizing or rotating: panels hide. */
  busy: boolean
}

/**
 * Everything the engine needs from outside (spec §5). Pandora is one host; a standalone product would be another.
 * The engine imports nothing else from the app.
 */
export interface EngineHost {
  /** A palette name (`yellow`), a hex, or a role: `canvas`, `grid`, `ink` (text), `selection`, `muted`. */
  color(name: string): string
  fontFamily: string
  /** The document changed (after every command, undo or redo). */
  onChange(document: BoardDocument): void
  onStateChange(state: EngineState): void
  /** The user asked to edit an item's text: the host opens its editor over {@link Engine.editorFrame}. */
  onEditText(item: BoardItem): void
}
