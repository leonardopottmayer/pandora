import { useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { Engine } from '../engine/Engine'

interface Props {
  engine: Engine
  /** The frames' ids in presenting order. */
  frames: string[]
  onExit: () => void
  openLink: (href: string) => void
  /** The frame an item is in (W5: an item link goes to its frame). */
  frameOf: (id: string) => string | null
}

const NEXT = new Set(['ArrowRight', 'ArrowDown', ' ', 'PageDown', 'Enter'])
const BACK = new Set(['ArrowLeft', 'ArrowUp', 'PageUp', 'Backspace'])

/**
 * Present mode (spec Q6): over the board, which shows one frame at a time fit to the screen. It takes every key and
 * click, so the board is read-only meanwhile; a click on a link opens it, anywhere else goes forward.
 */
export function PresentOverlay({ engine, frames, onExit, openLink, frameOf }: Props) {
  const { t } = useTranslation()
  const [index, setIndex] = useState(0)
  const [counter, setCounter] = useState(true)
  const self = useRef<HTMLDivElement>(null)
  const go = (i: number) => {
    setIndex(Math.max(0, Math.min(frames.length - 1, i)))
    setCounter(true)
  }

  useEffect(() => {
    self.current?.focus()
    const show = () => engine.showFrame(frames[index], true)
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
      onClick={(e) => {
        const r = e.currentTarget.getBoundingClientRect()
        const href = engine.linkAtScreen({ x: e.clientX - r.left, y: e.clientY - r.top })
        const frame = href?.startsWith('item:') ? frames.indexOf(frameOf(href.slice(5)) ?? '') : -1
        if (frame >= 0) go(frame)
        else if (href && !href.startsWith('item:')) openLink(href)
        else go(index + 1)
      }}
      onWheel={(e) => go(index + (e.deltaY > 0 ? 1 : -1))}
      onKeyDown={(e) => {
        e.preventDefault()
        if (NEXT.has(e.key)) go(index + 1)
        else if (BACK.has(e.key)) go(index - 1)
        else if (e.key === 'Home') go(0)
        else if (e.key === 'End') go(frames.length - 1)
        else if (e.key === 'Escape') onExit()
      }}
    >
      <div
        className="pointer-events-none absolute bottom-6 left-1/2 -translate-x-1/2 rounded-full px-3 py-1 text-sm text-white transition-opacity duration-500"
        style={{ background: 'rgba(0, 0, 0, 0.55)', opacity: counter ? 1 : 0 }}
      >
        {index + 1} / {frames.length}
      </div>
    </div>
  )
}
