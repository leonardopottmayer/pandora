import { useEffect, useRef, useState } from 'react'
import { theme } from 'antd'
import { AppstoreOutlined } from '@ant-design/icons'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { documentPicture } from '../engine/picture'
import type { BoardDocument } from '../engine/model'
import { boardColor } from '../lib/palette'

/** Pictures already drawn, by document and theme: reopening the gallery draws nothing again. */
const drawn = new WeakMap<BoardDocument, Map<string, string | null>>()

/** Drawing jobs, run a few per animation frame so the page never stalls. */
const queue: (() => void)[] = []
let running = false

function run() {
  const end = performance.now() + 8
  do queue.shift()?.()
  while (queue.length && performance.now() < end)
  if (queue.length) requestAnimationFrame(run)
  else running = false
}

function schedule(job: () => void) {
  queue.push(job)
  if (!running) {
    running = true
    requestAnimationFrame(run)
  }
}

/** A template's document drawn small once it comes into view; an icon while waiting or when it is empty. */
export function TemplatePreview({ document }: { document: BoardDocument }) {
  const { token } = theme.useToken()
  const { isDark } = usePreferences()
  const key = `${isDark ? 'dark' : 'light'}|${token.fontFamily}`
  // Read from the cache on every render; the state only says a drawing finished.
  const [, setDrawnCount] = useState(0)
  const src = drawn.get(document)?.get(key)
  const ref = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (drawn.get(document)?.has(key) || typeof IntersectionObserver === 'undefined') return
    let alive = true
    const observer = new IntersectionObserver(([entry]) => {
      if (!entry?.isIntersecting) return
      observer.disconnect()
      schedule(() => {
        if (!alive) return
        const canvas = documentPicture(document, {
          color: (c) => boardColor(c, isDark),
          fontFamily: token.fontFamily,
          onChange: () => {},
          onStateChange: () => {},
          onEditText: () => {},
          onEditTitle: () => {},
        })
        const url = canvas?.toDataURL('image/png') ?? null
        if (!drawn.has(document)) drawn.set(document, new Map())
        drawn.get(document)!.set(key, url)
        setDrawnCount((n) => n + 1)
      })
    })
    if (ref.current) observer.observe(ref.current)
    return () => {
      alive = false
      observer.disconnect()
    }
  }, [document, key, isDark, token.fontFamily])

  return (
    <div ref={ref} className="flex h-full w-full items-center justify-center">
      {src ? <img src={src} alt="" className="h-full w-full object-contain" /> : <AppstoreOutlined />}
    </div>
  )
}
