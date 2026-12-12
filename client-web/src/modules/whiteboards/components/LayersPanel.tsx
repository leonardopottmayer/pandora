import { useTranslation } from 'react-i18next'
import { Button, Tooltip, Typography, theme } from 'antd'
import { CloseOutlined, DeleteOutlined, EyeInvisibleOutlined, EyeOutlined, LockOutlined, UnlockOutlined } from '@ant-design/icons'
import type { Engine } from '../engine/Engine'
import { newId } from '../engine/model'
import { Field, Section } from './DbPanel'

export interface Layer {
  id: string
  name: string
  hidden?: boolean
  locked?: boolean
}

interface Props {
  engine: Engine
  /** How many items are selected: the "move here" buttons need some. */
  selected: number
  onClose: () => void
}

/** The board's named layers (`board.layers`): hide, lock, rename, order, and put the selection on one. */
export function LayersPanel({ engine, selected, onClose }: Props) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const layers = (engine.setting('layers') as Layer[] | undefined) ?? []
  const save = (next: Layer[]) => engine.setSetting('layers', next.length ? next : undefined)
  const change = (id: string, patch: Partial<Layer>) =>
    save(layers.map((l) => {
      if (l.id !== id) return l
      const next = { ...l, ...patch }
      // false is the default: left out, as the backend's example shows.
      if (!next.hidden) delete next.hidden
      if (!next.locked) delete next.locked
      return next
    }))
  const add = () => save([...layers, { id: newId(), name: t('whiteboards.layers.newName', { n: layers.length + 1 }) }])

  return (
    <div
      className="absolute bottom-16 right-4 top-4 z-40 flex w-80 flex-col overflow-hidden rounded-lg"
      style={{ background: token.colorBgElevated, boxShadow: token.boxShadowSecondary }}
      aria-label={t('whiteboards.layers.title')}
      onPointerDown={(e) => e.stopPropagation()}
    >
      <div className="flex items-center justify-between px-3 py-2" style={{ borderBottom: `1px solid ${token.colorBorderSecondary}` }}>
        <Typography.Text strong>{t('whiteboards.layers.title')}</Typography.Text>
        <Button type="text" size="small" icon={<CloseOutlined />} aria-label={t('common.close')} onClick={onClose} />
      </div>
      <div className="flex-1 overflow-y-auto px-3 py-2">
        <Section title={t('whiteboards.layers.title')} onAdd={layers.length < 20 ? add : undefined}>
          {layers.map((layer) => (
            <div key={layer.id} className="flex items-center gap-1">
              <Tooltip title={t(layer.hidden ? 'whiteboards.layers.show' : 'whiteboards.layers.hide')}>
                <Button type="text" size="small" icon={layer.hidden ? <EyeInvisibleOutlined /> : <EyeOutlined />} aria-label={t(layer.hidden ? 'whiteboards.layers.show' : 'whiteboards.layers.hide')} onClick={() => change(layer.id, { hidden: !layer.hidden })} />
              </Tooltip>
              <Tooltip title={t(layer.locked ? 'whiteboards.layers.unlock' : 'whiteboards.layers.lock')}>
                <Button type="text" size="small" icon={layer.locked ? <LockOutlined /> : <UnlockOutlined />} aria-label={t(layer.locked ? 'whiteboards.layers.unlock' : 'whiteboards.layers.lock')} onClick={() => change(layer.id, { locked: !layer.locked })} />
              </Tooltip>
              <div className="min-w-0 flex-1">
                <Field value={layer.name} onCommit={(name) => name.trim() && change(layer.id, { name: name.trim().slice(0, 100) })} />
              </div>
              <Button type="text" size="small" icon={<DeleteOutlined />} aria-label={t('whiteboards.layers.remove')} onClick={() => engine.removeLayer(layer.id)} />
            </div>
          ))}
          {!layers.length && <Typography.Text type="secondary" className="text-xs">{t('whiteboards.layers.empty')}</Typography.Text>}
        </Section>
        <Section title={t('whiteboards.layers.moveSelection')}>
          <div className="flex flex-wrap gap-1">
            <Button size="small" disabled={!selected} onClick={() => engine.moveSelectionToLayer(null)}>{t('whiteboards.layers.base')}</Button>
            {layers.map((layer) => (
              <Button key={layer.id} size="small" disabled={!selected} onClick={() => engine.moveSelectionToLayer(layer.id)}>{layer.name}</Button>
            ))}
          </div>
          <Typography.Text type="secondary" className="text-xs">{t('whiteboards.layers.hint')}</Typography.Text>
        </Section>
      </div>
    </div>
  )
}
