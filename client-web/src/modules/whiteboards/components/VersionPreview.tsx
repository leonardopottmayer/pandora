import { useEffect, useRef } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Tooltip, Typography, theme } from 'antd'
import { Engine } from '../engine/Engine'
import type { EngineHost } from '../engine/host'
import type { BoardDocument } from '../engine/model'

interface Props {
  host: EngineHost
  document: BoardDocument
  /** What the bar says the version is ("9 Dec, 14:32 · Before the redesign"). */
  label: string
  /** False while the live board has changes not saved yet: a restore would lose them. */
  canRestore: boolean
  onRestore: () => void
  onBack: () => void
}

/**
 * An earlier state of the board shown over the live one, in an engine of its own that only pans and zooms: the live
 * board underneath keeps its state and its unsaved changes.
 */
export function VersionPreview({ host, document, label, canRestore, onRestore, onBack }: Props) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const container = useRef<HTMLDivElement>(null)

  useEffect(() => {
    const engine = new Engine(container.current!, host, document, { readOnly: true })
    engine.focus()
    return () => {
      engine.destroy()
    }
    // One engine per version shown; the host is the page's own and does not change.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [document])

  return (
    <div className="absolute inset-0 z-30" style={{ background: token.colorBgLayout }}>
      <div ref={container} className="absolute inset-0" aria-label={t('whiteboards.history.preview', { label })} role="application" />
      {/* Centred in the room the history panel (w-80 at right-4) leaves; the label gives way before the buttons. */}
      <div className="pointer-events-none absolute left-4 right-[21rem] top-4 z-10 flex justify-center">
        <div
          className="pointer-events-auto flex min-w-0 items-center gap-3 rounded-lg px-3 py-2"
          style={{ background: token.colorBgElevated, boxShadow: token.boxShadowSecondary }}
          onPointerDown={(e) => e.stopPropagation()}
        >
          <Typography.Text className="min-w-0" ellipsis={{ tooltip: true }}>{t('whiteboards.history.previewing', { label })}</Typography.Text>
          <Tooltip title={canRestore ? undefined : t('whiteboards.history.unsaved')}>
            <Button type="primary" size="small" disabled={!canRestore} onClick={onRestore}>
              {t('whiteboards.history.restore')}
            </Button>
          </Tooltip>
          <Button size="small" onClick={onBack}>{t('whiteboards.history.back')}</Button>
        </div>
      </div>
    </div>
  )
}
