import { useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { Rect } from '../engine/geometry'
import { CODE_BACKGROUND, scopeColor } from '../engine/highlight'
import { CODE_FONT_SIZE, CODE_LINE_HEIGHT, CODE_PADDING } from '../engine/items/code/code'
import { MONOSPACE } from '../engine/textLayout'

interface Props {
  frame: { rect: Rect; rotation: number; zoom: number }
  initial: string
  dark: boolean
  onDone: (code: string) => void
}

const INDENT = '  '

/** The lines a selection touches: the start of the first and the end of the last. */
function lineSpan(value: string, start: number, end: number) {
  const from = value.lastIndexOf('\n', start - 1) + 1
  const next = value.indexOf('\n', Math.max(start, end - 1))
  return { from, to: next < 0 ? value.length : next }
}

/**
 * A code block's editor (W6 D2): a plain text box laid over the block, in its font, line height and colors. Tab
 * indents by two spaces (each line of a selection), Shift+Tab takes them off; Esc or a click outside ends the edit.
 */
export function CodeEditor({ frame, initial, dark, onDone }: Props) {
  const { t } = useTranslation()
  const box = useRef<HTMLTextAreaElement>(null)
  const done = useRef(false)
  const [value, setValue] = useState(initial)
  const finish = useRef(() => {})
  useEffect(() => {
    finish.current = () => {
      if (done.current) return
      done.current = true
      onDone(box.current?.value ?? value)
    }
  }, [onDone, value])

  useEffect(() => {
    const area = box.current
    area?.focus()
    area?.setSelectionRange(area.value.length, area.value.length)
    const onDown = (e: PointerEvent) => {
      if (e.target !== box.current) finish.current()
    }
    document.addEventListener('pointerdown', onDown, true)
    return () => document.removeEventListener('pointerdown', onDown, true)
  }, [])

  function indent(outdent: boolean) {
    const area = box.current!
    const { selectionStart: start, selectionEnd: end } = area
    if (!outdent && start === end) {
      area.setRangeText(INDENT, start, end, 'end')
    } else {
      const { from, to } = lineSpan(area.value, start, end)
      const lines = area.value.slice(from, to).split('\n')
      const changed = lines.map((line) => (outdent ? line.replace(/^ {1,2}/, '') : INDENT + line)).join('\n')
      area.setRangeText(changed, from, to, 'select')
    }
    setValue(area.value)
  }

  const { rect, rotation, zoom } = frame
  const lines = value.split('\n').length
  return (
    <div className="pointer-events-none absolute z-20" style={{ left: rect.x, top: rect.y, width: rect.w, transform: `rotate(${rotation}deg)`, transformOrigin: `${rect.w / 2}px ${rect.h / 2}px` }}>
      <textarea
        ref={box}
        aria-label={t('whiteboards.code.editor')}
        spellCheck={false}
        wrap="off"
        value={value}
        onChange={(e) => setValue(e.target.value)}
        onKeyDown={(e) => {
          // Keys typed here are the editor's, not the board's or the app's.
          e.stopPropagation()
          if (e.key === 'Escape') {
            e.preventDefault()
            finish.current()
          } else if (e.key === 'Tab') {
            e.preventDefault()
            indent(e.shiftKey)
          }
        }}
        className="pointer-events-auto block resize-none overflow-hidden border-0 outline-none"
        style={{
          width: rect.w,
          height: (CODE_PADDING.top + lines * CODE_LINE_HEIGHT + CODE_PADDING.bottom) * zoom,
          padding: `${CODE_PADDING.top * zoom}px ${CODE_PADDING.right * zoom}px ${CODE_PADDING.bottom * zoom}px ${CODE_PADDING.left * zoom}px`,
          fontFamily: MONOSPACE,
          fontSize: CODE_FONT_SIZE * zoom,
          lineHeight: `${CODE_LINE_HEIGHT * zoom}px`,
          tabSize: 4,
          borderRadius: 8 * zoom,
          background: dark ? CODE_BACKGROUND.dark : CODE_BACKGROUND.light,
          color: scopeColor('', dark),
          caretColor: scopeColor('', dark),
        }}
      />
    </div>
  )
}
