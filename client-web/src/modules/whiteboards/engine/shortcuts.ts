import type { ToolName } from './host'

/** A shortcut of the board (spec Q4): the keys shown in the dialog, and the tool it picks, if it picks one. */
export interface Shortcut {
  /** The i18n key under `whiteboards.shortcuts`. */
  action: string
  keys: string
  tool?: ToolName
  shape?: string
}

/** The one list the engine and the shortcuts dialog read. */
export const SHORTCUTS: Shortcut[] = [
  { action: 'select', keys: 'V', tool: 'select' },
  { action: 'sticky', keys: 'N', tool: 'sticky' },
  { action: 'text', keys: 'T', tool: 'text' },
  { action: 'rectangle', keys: 'R', tool: 'shape', shape: 'basic.rectangle' },
  { action: 'ellipse', keys: 'O', tool: 'shape', shape: 'basic.ellipse' },
  { action: 'diamond', keys: 'D', tool: 'shape', shape: 'basic.diamond' },
  { action: 'connector', keys: 'C', tool: 'connector' },
  { action: 'frame', keys: 'F', tool: 'frame' },
  { action: 'pen', keys: 'P', tool: 'pen' },
  { action: 'eraser', keys: 'E', tool: 'eraser' },
  { action: 'copy', keys: 'Ctrl+C' },
  { action: 'cut', keys: 'Ctrl+X' },
  { action: 'paste', keys: 'Ctrl+V' },
  { action: 'duplicate', keys: 'Ctrl+D' },
  { action: 'group', keys: 'Ctrl+G' },
  { action: 'lock', keys: 'Ctrl+Shift+L' },
  { action: 'copyStyle', keys: 'Ctrl+Alt+C' },
  { action: 'pasteStyle', keys: 'Ctrl+Alt+V' },
  { action: 'ungroup', keys: 'Ctrl+Shift+G' },
  { action: 'forward', keys: 'Ctrl+]' },
  { action: 'backward', keys: 'Ctrl+[' },
  { action: 'front', keys: 'Ctrl+Shift+]' },
  { action: 'back', keys: 'Ctrl+Shift+[' },
  { action: 'undo', keys: 'Ctrl+Z' },
  { action: 'redo', keys: 'Ctrl+Shift+Z' },
  { action: 'selectAll', keys: 'Ctrl+A' },
  { action: 'delete', keys: 'Delete' },
  { action: 'edit', keys: 'Enter' },
  { action: 'nudge', keys: '← ↑ → ↓' },
  { action: 'pan', keys: 'Space' },
  { action: 'zoom', keys: '+ − 0 1' },
  { action: 'snapOff', keys: 'Alt' },
  { action: 'quickAdd', keys: '●' },
  { action: 'bend', keys: '◦' },
  { action: 'treeChild', keys: 'Tab' },
  { action: 'treeSibling', keys: 'Enter' },
  { action: 'treeFold', keys: '⊖' },
  { action: 'export', keys: 'Ctrl+Shift+E' },
  { action: 'present', keys: 'Ctrl+Enter' },
  { action: 'help', keys: '?' },
]

/** The tool a single key without modifiers picks. */
export const toolShortcut = (key: string): Shortcut | undefined =>
  SHORTCUTS.find((s) => s.tool && s.keys === key.toUpperCase())
