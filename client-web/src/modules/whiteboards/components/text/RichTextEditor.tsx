import { useEffect, useRef, useState } from 'react'
import { EditorContent, useEditor } from '@tiptap/react'
import type { Rect } from '../../engine/geometry'
import type { RichText } from '../../engine/model'
import { LINE_HEIGHT, type Align, type VAlign } from '../../engine/textLayout'
import { fromDoc, toDoc } from './convert'
import { boardTextExtensions } from './extensions'
import { TextToolbar } from './TextToolbar'
import './boardText.css'

/** Where an edit goes on when it ends with a key: a tree's child or sibling (W3), a grid's next, previous or lower cell (W6). */
export type EditNext = 'child' | 'sibling' | 'next' | 'previous' | 'below'

interface Props {
  /** `valign` places the text in its box; `grow` lets the box grow with it (free text, W1 D1). */
  frame: { rect: Rect; rotation: number; zoom: number; text: Rect; valign: VAlign; grow?: boolean }
  initial: RichText | undefined
  fontSize: number
  fontFamily: string
  align: Align
  ink: string
  link: string
  resolve: (color: string) => string
  onAlign?: (align: Align) => void
  /** In a tree (W3 D6): Tab ends the edit and adds a child, Enter a sibling (Shift+Enter is a new line); not in a list. */
  treeKeys?: { child: boolean; sibling: boolean }
  /** In a grid cell (W6 D3): Tab ends the edit and goes to the next cell, Shift+Tab the previous, Enter the one below. */
  cellKeys?: boolean
  /** What was typed before the editor opened (between two tree nodes): text put in once it is ready, and a Tab or Enter
   * typed after it, which ends this edit at once. */
  typed?: () => { text: string; next?: EditNext }
  onDone: (text: RichText, next?: EditNext) => void
}

const PLACE: Record<VAlign, string> = { top: 'items-start', middle: 'items-center', bottom: 'items-end' }

/**
 * TipTap laid exactly over the item's text box (same font, line height, list indent and alignment as the canvas),
 * rotated with the item, with a formatting bar above it. Esc or a click outside ends the edit.
 */
export function RichTextEditor({ frame, initial, fontSize, fontFamily, align, ink, link, resolve, onAlign, treeKeys, cellKeys, typed, onDone }: Props) {
  const root = useRef<HTMLDivElement>(null)
  const done = useRef(false)
  const [linkOpen, setLinkOpen] = useState(false)
  const finish = useRef<(next?: EditNext) => void>(() => {})
  const keys = useRef(treeKeys)
  useEffect(() => {
    keys.current = treeKeys
  }, [treeKeys])

  const editor = useEditor({
    extensions: boardTextExtensions(resolve, () => setLinkOpen(true)),
    content: toDoc(initial),
    autofocus: 'end',
    shouldRerenderOnTransaction: true,
    editorProps: {
      handleKeyDown: (view, event) => {
        if (event.key === 'Escape') {
          finish.current()
          return true
        }
        const { $from } = view.state.selection
        const inList = [...Array($from.depth + 1).keys()].some((d) => $from.node(d).type.name === 'listItem')
        const cell = cellKeys && !inList ? (event.key === 'Tab' ? (event.shiftKey ? 'previous' : 'next') : event.key === 'Enter' && !event.shiftKey ? 'below' : null) : null
        const next = cell ?? (event.shiftKey || inList ? null : event.key === 'Tab' && keys.current?.child ? 'child' : event.key === 'Enter' && keys.current?.sibling ? 'sibling' : null)
        if (!next) return false
        event.preventDefault()
        finish.current(next)
        return true
      },
    },
  })

  useEffect(() => {
    finish.current = (next) => {
      if (done.current || !editor) return
      done.current = true
      onDone(fromDoc(editor.getJSON()), next)
    }
  }, [editor, onDone])

  const take = useRef(typed)
  useEffect(() => {
    if (!editor || !take.current) return
    // Once: React's strict mode runs this twice, and the second would take the next node's keys.
    const { text, next } = take.current()
    take.current = undefined
    // Focused at once, so no key typed from here on goes to the board.
    editor.chain().insertContent(text).focus('end', { scrollIntoView: false }).run()
    if (next) finish.current(next)
  }, [editor])

  // A click anywhere but the editor, its bar or their popups ends the edit.
  useEffect(() => {
    const onDown = (e: PointerEvent) => {
      const target = e.target as Element | null
      if (root.current?.contains(target) || target?.closest('.wb-text-ui')) return
      finish.current()
    }
    document.addEventListener('pointerdown', onDown, true)
    return () => document.removeEventListener('pointerdown', onDown, true)
  }, [])

  const { rect, rotation, zoom, text } = frame
  return (
    <>
      {editor && (
        <TextToolbar
          editor={editor}
          anchor={rect}
          align={align}
          linkOpen={linkOpen}
          onLinkOpen={setLinkOpen}
          resolve={resolve}
          onAlign={onAlign}
        />
      )}
      <div
        className="pointer-events-none absolute z-20"
        style={{ left: rect.x, top: rect.y, width: rect.w, height: rect.h, transform: `rotate(${rotation}deg)` }}
      >
        <div
          ref={root}
          className={`wb-text pointer-events-auto absolute flex ${PLACE[frame.valign]}`}
          style={{ left: text.x * zoom, top: text.y * zoom, width: text.w * zoom, [frame.grow ? 'minHeight' : 'height']: text.h * zoom }}
          // Keys typed here are the editor's, not the board's or the app's (Ctrl+K search, Delete…).
          onKeyDown={(e) => e.stopPropagation()}
        >
          <EditorContent
            editor={editor}
            className={frame.grow ? 'w-full' : 'max-h-full w-full overflow-y-auto'}
            style={{
              fontFamily,
              fontSize: fontSize * zoom,
              lineHeight: LINE_HEIGHT,
              color: ink,
              textAlign: align,
              ['--wb-link' as string]: link,
            }}
          />
        </div>
      </div>
    </>
  )
}
