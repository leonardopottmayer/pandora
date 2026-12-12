import { useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { Engine } from '../engine/Engine'
import { slideNotes } from '../engine/items/slide'

interface Props {
  engine: Engine
  /** The frames' ids in presenting order. */
  frames: string[]
  onExit: () => void
}

const NEXT = new Set(['ArrowRight', 'ArrowDown', ' ', 'PageDown', 'Enter'])
const BACK = new Set(['ArrowLeft', 'ArrowUp', 'PageUp', 'Backspace'])

/**
 * Present mode: over the board, which shows one frame at a time fit to the screen. It takes every key and click, so the
 * board is read-only meanwhile; a click goes forward. ponytail: links in text are not followed while presenting.
 */
export function PresentOverlay({ engine, frames, onExit }: Props) {
  const { t } = useTranslation()
  const [index, setIndex] = useState(0)
  const [counter, setCounter] = useState(true)
  // N shows the slide's speaker notes along the bottom (a second screen is not ours to open).
  const [notesOn, setNotesOn] = useState(false)
  const current = engine.item(frames[index])
  const notes = current ? slideNotes(current) : ''
  const self = useRef<HTMLDivElement>(null)
  const go = (i: number) => {
    setIndex(Math.max(0, Math.min(frames.length - 1, i)))
    setCounter(true)
  }

  useEffect(() => {
    self.current?.focus()
    const show = () => engine.showFrame(frames[index])
    // The screen's size changes as full screen comes and goes: fit again after it settles.
    const frame = requestAnimationFrame(show)
    window.addEventListener('resize', show)
    const timer = window.setTimeout(() => setCounter(false), 1500)
    return () => {
      cancelAnimationFrame(frame)
      window.removeEventListener('resize', show)
      window.clearTimeout(timer)
    }
  }, [engine, frames, index])

  return (
    <div
      ref={self}
      tabIndex={-1}
      role="presentation"
      aria-label={t('whiteboards.present.title')}
      className="absolute inset-0 z-30 outline-none"
      onMouseMove={() => setCounter(true)}
      onClick={() => go(index + 1)}
      onWheel={(e) => go(index + (e.deltaY > 0 ? 1 : -1))}
      onKeyDown={(e) => {
        e.preventDefault()
        if (NEXT.has(e.key)) go(index + 1)
        else if (BACK.has(e.key)) go(index - 1)
        else if (e.key === 'Home') go(0)
        else if (e.key === 'End') go(frames.length - 1)
        else if (e.key === 'Escape') onExit()
        else if (e.key === 'n' || e.key === 'N') setNotesOn(!notesOn)
      }}
    >
      <div
        className="pointer-events-none absolute bottom-6 left-1/2 -translate-x-1/2 rounded-full px-3 py-1 text-sm text-white transition-opacity duration-500"
        style={{ background: 'rgba(0, 0, 0, 0.55)', opacity: counter ? 1 : 0 }}
      >
        {index + 1} / {frames.length}
        {notes && !notesOn && <span className="ml-2 opacity-75">· {t('whiteboards.present.notesKey')}</span>}
      </div>
      {notesOn && notes && (
        <div
          className="absolute inset-x-6 bottom-16 max-h-[30%] overflow-y-auto whitespace-pre-wrap rounded-lg px-4 py-3 text-base text-white"
          style={{ background: 'rgba(0, 0, 0, 0.75)' }}
          aria-label={t('whiteboards.slides.notes')}
        >
          {notes}
        </div>
      )}
    </div>
  )
}
