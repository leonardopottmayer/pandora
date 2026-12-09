import { useEffect, useRef, useState } from 'react'
import { EditorContent, useEditor } from '@tiptap/react'
import type { Rect } from '../../engine/geometry'
import type { RichText } from '../../engine/model'
import { LINE_HEIGHT, type Align, type VAlign } from '../../engine/textLayout'
import { fromDoc, toDoc } from './convert'
import { boardTextExtensions } from './extensions'
import { TextToolbar } from './TextToolbar'
import './boardText.css'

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
  onDone: (text: RichText) => void
}

const PLACE: Record<VAlign, string> = { top: 'items-start', middle: 'items-center', bottom: 'items-end' }

/**
 * TipTap laid exactly over the item's text box (same font, line height, list indent and alignment as the canvas),
 * rotated with the item, with a formatting bar above it. Esc or a click outside ends the edit.
 */
export function RichTextEditor({ frame, initial, fontSize, fontFamily, align, ink, link, resolve, onAlign, onDone }: Props) {
  const root = useRef<HTMLDivElement>(null)
  const done = useRef(false)
  const [linkOpen, setLinkOpen] = useState(false)
  const finish = useRef<() => void>(() => {})

  const editor = useEditor({
    extensions: boardTextExtensions(resolve, () => setLinkOpen(true)),
    content: toDoc(initial),
    autofocus: 'end',
    shouldRerenderOnTransaction: true,
    editorProps: {
      handleKeyDown: (_view, event) => {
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
