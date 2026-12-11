import { useEffect, useRef } from 'react'
import { useTranslation } from 'react-i18next'
import type { EditorFrame } from '../engine/Engine'
import { LINE_HEIGHT } from '../engine/textLayout'

interface Props {
  frame: EditorFrame
  /** The text as plain lines, and its color on the item's fill. */
  initial: string
  ink: string
  onDone: (text: string) => void
}

// ponytail: plain text only; rich text (TipTap, marks, lists) replaces this editor in the next piece.
/** Edits an item's text right where the canvas draws it: same box, font, size, alignment and rotation. */
export function TextEditor({ frame, initial, ink, onDone }: Props) {
  const { t } = useTranslation()
  const ref = useRef<HTMLDivElement>(null)
  const done = useRef(false)

  useEffect(() => {
    const el = ref.current!
    el.innerText = initial
    el.focus()
    // The caret at the end.
    const range = document.createRange()
    range.selectNodeContents(el)
    range.collapse(false)
    window.getSelection()?.removeAllRanges()
    window.getSelection()?.addRange(range)
    // Once, when it opens: the text is the element's from then on.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  const finish = () => {
    if (done.current) return
    done.current = true
    onDone(ref.current?.innerText.replace(/\n$/, '') ?? '')
  }

  const { rect, zoom, text } = frame
  return (
    <div
      className="absolute z-10"
      style={{ left: rect.x, top: rect.y, width: rect.w, height: rect.h, transform: frame.rotation ? `rotate(${frame.rotation}deg)` : undefined }}
    >
      <div
        className="absolute flex flex-col"
        style={{
          left: text.x * zoom, top: text.y * zoom, width: text.w * zoom, minHeight: frame.grow ? undefined : text.h * zoom,
          justifyContent: frame.valign === 'top' ? 'flex-start' : frame.valign === 'bottom' ? 'flex-end' : 'center',
        }}
      >
        <div
          ref={ref}
          role="textbox"
          aria-multiline
          aria-label={t('whiteboards.board.editText')}
          contentEditable="plaintext-only"
          suppressContentEditableWarning
          className="whitespace-pre-wrap break-words outline-none"
          style={{ font: `${frame.size * zoom}px ${frame.family}`, lineHeight: LINE_HEIGHT, textAlign: frame.align, color: ink, caretColor: ink }}
          onBlur={finish}
          onKeyDown={(e) => {
            e.stopPropagation()
            if (e.key === 'Escape') finish()
          }}
        />
      </div>
    </div>
  )
}
