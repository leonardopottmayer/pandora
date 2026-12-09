import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Input, Typography, theme } from 'antd'
import { CloseOutlined, DownOutlined, UpOutlined } from '@ant-design/icons'
import type { Engine } from '../engine/Engine'

interface Props {
  engine: Engine
  /** Where it sits from the stage's right edge, past an open side panel. */
  right: number
  onClose: () => void
}

/**
 * Find on the board (W5 D1): the matches in reading order, case and accents left out; Enter and Shift+Enter step
 * through them, the board shows each one outlined. Closing keeps the view where it is.
 */
export function FindBar({ engine, right, onClose }: Props) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const [query, setQuery] = useState('')
  const [matches, setMatches] = useState<string[]>([])
  const [index, setIndex] = useState(0)

  function search(value: string) {
    setQuery(value)
    const found = engine.find(value)
    setMatches(found)
    setIndex(0)
    engine.showFound(found[0] ?? null)
  }

  function step(by: number) {
    if (!matches.length) return
    const next = (index + by + matches.length) % matches.length
    setIndex(next)
    engine.showFound(matches[next])
  }

  function close() {
    engine.showFound(null)
    onClose()
    engine.focus()
  }

  return (
    <div
      role="search"
      className="absolute top-4 z-20 flex items-center gap-1 rounded-lg px-2 py-1"
      style={{ right, background: token.colorBgElevated, boxShadow: token.boxShadowSecondary }}
      onPointerDown={(e) => e.stopPropagation()}
    >
      <Input
        autoFocus
        size="small"
        variant="borderless"
        className="w-48"
        value={query}
        placeholder={t('whiteboards.find.placeholder')}
        aria-label={t('whiteboards.find.placeholder')}
        onChange={(e) => search(e.target.value)}
        onKeyDown={(e) => {
          if (e.key === 'Enter') step(e.shiftKey ? -1 : 1)
          else if (e.key === 'Escape') close()
          else if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'f') e.currentTarget.select()
          else return
          e.preventDefault()
        }}
      />
      <Typography.Text type="secondary" className="w-16 shrink-0 text-center text-xs" aria-live="polite">
        {query.trim() ? (matches.length ? t('whiteboards.find.count', { at: index + 1, total: matches.length }) : t('whiteboards.find.none')) : ''}
      </Typography.Text>
      <Button type="text" size="small" icon={<UpOutlined />} aria-label={t('whiteboards.find.previous')} disabled={!matches.length} onClick={() => step(-1)} />
      <Button type="text" size="small" icon={<DownOutlined />} aria-label={t('whiteboards.find.next')} disabled={!matches.length} onClick={() => step(1)} />
      <Button type="text" size="small" icon={<CloseOutlined />} aria-label={t('common.close')} onClick={close} />
    </div>
  )
}
