import { useEffect, useRef, useState } from 'react'
import { EditorContent, useEditor } from '@tiptap/react'
import type { EditorFrame } from '../../engine/Engine'
import type { RichText } from '../../engine/text'
import { LINE_HEIGHT, type Align, type VAlign } from '../../engine/textLayout'
import { fromDoc, toDoc } from './convert'
import { boardTextExtensions } from './extensions'
import { TextToolbar } from './TextToolbar'
import './boardText.css'

interface Props {
  frame: EditorFrame
  initial: RichText | undefined
  align: Align
  ink: string
  link: string
  resolve: (color: string) => string
  /** Plain text (code): no formatting bar. */
  plain?: boolean
  /** A document's text: headings, to-dos, quotes and dividers too. */
  blocks?: boolean
  /** Tab outside a list ends the edit and calls this (a tree node: add a child, or a sibling with Shift). */
  onTab?: (shift: boolean) => void
  onAlign: (align: Align) => void
  onDone: (text: RichText) => void
}

const PLACE: Record<VAlign, string> = { top: 'items-start', middle: 'items-center', bottom: 'items-end' }

/**
 * TipTap laid exactly over the item's text box (same font, line height, list indent and alignment as the canvas),
 * rotated with the item, with a formatting bar above it. Esc or a click outside ends the edit.
 */
// ponytail: plain text still takes the editor's typing shortcuts ("- " starts a list, saved back as "- "); a plain
// textarea if code blocks need them off.
export function RichTextEditor({ frame, initial, align, ink, link, resolve, plain, blocks, onTab, onAlign, onDone }: Props) {
  const root = useRef<HTMLDivElement>(null)
  const done = useRef(false)
  const tab = useRef(onTab)
  useEffect(() => {
    tab.current = onTab
  }, [onTab])
  const [linkOpen, setLinkOpen] = useState(false)
  const finish = useRef<() => void>(() => {})

  const editor = useEditor({
    extensions: boardTextExtensions(resolve, () => setLinkOpen(true), blocks),
    content: toDoc(initial),
    autofocus: 'end',
    shouldRerenderOnTransaction: true,
    editorProps: {
      handleKeyDown: (view, event) => {
        const { $from } = view.state.selection
        const inList = Array.from({ length: $from.depth + 1 }, (_, d) => $from.node(d).type.name).includes('listItem')
        if (event.key === 'Tab' && tab.current && !inList) {
          event.preventDefault()
          finish.current()
          tab.current(event.shiftKey)
          return true
        }
        if (event.key !== 'Escape') return false
        finish.current()
        return true
      },
    },
  })

  useEffect(() => {
    finish.current = () => {
      if (done.current || !editor) return
      done.current = true
      onDone(fromDoc(editor.getJSON()))
    }
  }, [editor, onDone])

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
      {editor && !plain && <TextToolbar editor={editor} anchor={rect} align={align} linkOpen={linkOpen} onLinkOpen={setLinkOpen} resolve={resolve} onAlign={onAlign} />}
      <div
        className="pointer-events-none absolute z-20"
        style={{ left: rect.x, top: rect.y, width: rect.w, height: rect.h, transform: rotation ? `rotate(${rotation}deg)` : undefined }}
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
            style={{ fontFamily: frame.family, fontSize: frame.size * zoom, lineHeight: LINE_HEIGHT, color: ink, textAlign: align, ['--wb-link' as string]: link }}
          />
        </div>
      </div>
    </>
  )
}
