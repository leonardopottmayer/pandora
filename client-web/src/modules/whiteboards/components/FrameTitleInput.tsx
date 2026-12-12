import { useTranslation } from 'react-i18next'
import { Input } from 'antd'
import { useRef } from 'react'
import type { Rect } from '../engine/geometry'
import type { TitleWay } from '../engine/registry'

interface Props {
  rect: Rect
  initial: string
  /** `way` when Enter or Tab ended it: the page may move to the next title. */
  onDone: (title: string | null, way?: TitleWay) => void
}

/** The input over a frame's title band; Enter or a click away saves, Esc leaves it as it was. */
export function FrameTitleInput({ rect, initial, onDone }: Props) {
  const { t } = useTranslation()
  const done = useRef(false)
  const finish = (title: string | null, way?: TitleWay) => {
    if (done.current) return
    done.current = true
    onDone(title, way)
  }
  return (
    <Input
      autoFocus
      size="small"
      maxLength={200}
      defaultValue={initial}
      placeholder={t('whiteboards.board.frameTitle')}
      aria-label={t('whiteboards.board.frameTitle')}
      className="!absolute z-20"
      style={{ left: rect.x, top: rect.y, width: Math.max(160, Math.min(rect.w, 360)) }}
      onFocus={(e) => e.target.select()}
      onBlur={(e) => finish(e.target.value.trim())}
      onKeyDown={(e) => {
        e.stopPropagation()
        if (e.key === 'Enter') finish(e.currentTarget.value.trim(), 'enter')
        else if (e.key === 'Tab') {
          e.preventDefault()
          finish(e.currentTarget.value.trim(), e.shiftKey ? 'back' : 'tab')
        }
        else if (e.key === 'Escape') finish(null)
      }}
    />
  )
}
