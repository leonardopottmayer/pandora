import { useRef, useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { theme } from 'antd'

const WIDTH_KEY = 'pandora.notes_sidebar_width'
const DEFAULT_WIDTH = 272
const MIN_WIDTH = 220
const MAX_WIDTH = 480
const KEY_STEP = 16

const clamp = (width: number) => Math.min(MAX_WIDTH, Math.max(MIN_WIDTH, Math.round(width)))

function readWidth() {
  try {
    const stored = Number(localStorage.getItem(WIDTH_KEY))
    return stored > 0 ? clamp(stored) : DEFAULT_WIDTH
  } catch {
    return DEFAULT_WIDTH
  }
}

/**
 * The Notes sidebar panel, with an edge to drag wider or narrower (double click goes back to the
 * default). The width is remembered per device and lives here, so dragging re-renders this panel
 * and not the page editor beside it. Sits in a row with a 16px gap: the edge fills that gap.
 */
export function ResizableSidebar({ children }: { children: ReactNode }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const [width, setWidth] = useState(readWidth)
  const drag = useRef<{ x: number; width: number } | null>(null)

  function store(next: number) {
    try {
      localStorage.setItem(WIDTH_KEY, String(next))
    } catch {
      // Private mode or blocked storage: the choice just lasts until the reload.
    }
  }

  function apply(next: number) {
    setWidth(clamp(next))
    store(clamp(next))
  }

  function endDrag() {
    if (!drag.current) return
    drag.current = null
    store(width)
  }

  return (
    <>
      <aside
        className="h-full shrink-0 overflow-hidden rounded-xl p-3"
        style={{ width, border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}
      >
        {children}
      </aside>
      <div
        role="separator"
        tabIndex={0}
        aria-orientation="vertical"
        aria-label={t('notes.resizeSidebar')}
        aria-valuenow={width}
        aria-valuemin={MIN_WIDTH}
        aria-valuemax={MAX_WIDTH}
        className="notes-sidebar-edge"
        onPointerDown={(event) => {
          if (event.button !== 0) return
          event.currentTarget.setPointerCapture(event.pointerId)
          drag.current = { x: event.clientX, width }
        }}
        onPointerMove={(event) => {
          if (drag.current) setWidth(clamp(drag.current.width + event.clientX - drag.current.x))
        }}
        onPointerUp={endDrag}
        onPointerCancel={endDrag}
        onDoubleClick={() => apply(DEFAULT_WIDTH)}
        onKeyDown={(event) => {
          if (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') return
          event.preventDefault()
          apply(width + (event.key === 'ArrowRight' ? KEY_STEP : -KEY_STEP))
        }}
      />
    </>
  )
}
