import { useEffect, useRef, useState } from 'react'
import type { Rect } from '../engine/geometry'
import { LINE_HEIGHT } from '../engine/textLayout'

interface Props {
  frame: { rect: Rect; rotation: number; zoom: number; text: Rect }
  initial: string
  fontSize: number
  fontFamily: string
  color: string
  onDone: (text: string) => void
}

/**
 * A textarea laid exactly over the item's text box (same width, font and line height as the canvas), rotated with
 * the item. Esc or clicking away ends the edit.
 */
export function TextEditor({ frame, initial, fontSize, fontFamily, color, onDone }: Props) {
  const [value, setValue] = useState(initial)
  const ref = useRef<HTMLTextAreaElement>(null)
  const done = useRef(false)

  useEffect(() => {
    const el = ref.current
    el?.focus()
    el?.select()
  }, [])

  const finish = () => {
    if (done.current) return
    done.current = true
    onDone(value)
  }

  const { rect, rotation, zoom, text } = frame
  return (
    <div
      className="pointer-events-none absolute z-20"
      style={{ left: rect.x, top: rect.y, width: rect.w, height: rect.h, transform: `rotate(${rotation}deg)` }}
    >
      <div
        className="pointer-events-auto absolute flex items-center"
        style={{ left: text.x * zoom, top: text.y * zoom, width: text.w * zoom, height: text.h * zoom }}
      >
        <textarea
          ref={ref}
          value={value}
          onChange={(e) => setValue(e.target.value)}
          onBlur={finish}
          onKeyDown={(e) => {
            e.stopPropagation()
            if (e.key === 'Escape') finish()
          }}
          className="w-full resize-none overflow-hidden border-0 bg-transparent p-0 text-center outline-none"
          style={{
            fontFamily,
            fontSize: fontSize * zoom,
            lineHeight: LINE_HEIGHT,
            color,
            maxHeight: '100%',
            // Grows with its text so it stays vertically centered like the canvas text (Chromium; elsewhere it fills the box).
            fieldSizing: 'content',
          } as React.CSSProperties}
        />
      </div>
    </div>
  )
}
