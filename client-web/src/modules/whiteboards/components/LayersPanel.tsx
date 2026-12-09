import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Input, Radio, Tooltip, Typography, theme } from 'antd'
import {
  ArrowDownOutlined, ArrowUpOutlined, CloseOutlined, DeleteOutlined, EyeInvisibleOutlined, EyeOutlined, ImportOutlined,
  LockOutlined, PlusOutlined, UnlockOutlined,
} from '@ant-design/icons'
import { BASE_LAYER, newId, type BoardLayer } from '../engine/model'

interface Props {
  layers: BoardLayer[]
  counts: Map<string, number>
  active: string
  /** Items are selected: each layer offers to take them. */
  canMove: boolean
  onChange: (layers: BoardLayer[]) => void
  onActive: (id: string) => void
  onMove: (id: string) => void
  onClose: () => void
}

const MAX_LAYERS = 50

/**
 * The board's layers (W5 D3): named sets of items that hide and lock together, not stacking levels. New items go to
 * the active one; the base layer holds the rest and cannot be renamed or deleted.
 */
export function LayersPanel({ layers, counts, active, canMove, onChange, onActive, onMove, onClose }: Props) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const [renaming, setRenaming] = useState<string | null>(null)
  const nameOf = (layer: BoardLayer) => (layer.id === BASE_LAYER ? t('whiteboards.layers.base') : (layer.name ?? ''))
  const set = (id: string, fields: Partial<BoardLayer>) => onChange(layers.map((l) => (l.id === id ? { ...l, ...fields } : l)))
  const shift = (i: number, by: number) => {
    const list = [...layers]
    ;[list[i], list[i + by]] = [list[i + by], list[i]]
    onChange(list)
  }
  const add = () => {
    const id = newId()
    onChange([...layers, { id, name: t('whiteboards.layers.newName', { n: layers.length }) }])
    onActive(id)
    setRenaming(id)
  }

  return (
    <div
      className="absolute bottom-16 right-4 top-4 z-10 flex w-80 flex-col overflow-hidden rounded-lg"
      style={{ background: token.colorBgElevated, boxShadow: token.boxShadowSecondary }}
      aria-label={t('whiteboards.layers.title')}
      onPointerDown={(e) => e.stopPropagation()}
    >
      <div className="flex items-center justify-between px-3 py-2" style={{ borderBottom: `1px solid ${token.colorBorderSecondary}` }}>
        <Typography.Text strong>{t('whiteboards.layers.title')}</Typography.Text>
        <span>
          <Tooltip title={t('whiteboards.layers.add')}>
            <Button type="text" size="small" icon={<PlusOutlined />} aria-label={t('whiteboards.layers.add')} disabled={layers.length >= MAX_LAYERS} onClick={add} />
          </Tooltip>
          <Button type="text" size="small" icon={<CloseOutlined />} aria-label={t('common.close')} onClick={onClose} />
        </span>
      </div>
      <Radio.Group value={active} onChange={(e) => onActive(e.target.value)} className="flex-1 overflow-y-auto p-1">
        <ol className="m-0 list-none p-0">
          {layers.map((layer, i) => (
            <li key={layer.id} className="flex items-center gap-1 rounded px-1 py-1" style={{ opacity: layer.hidden ? 0.55 : 1 }}>
              <Tooltip title={t('whiteboards.layers.active')}>
                <Radio value={layer.id} aria-label={t('whiteboards.layers.activeOf', { name: nameOf(layer) })} />
              </Tooltip>
              {renaming === layer.id ? (
                <Input
                  autoFocus
                  size="small"
                  maxLength={60}
                  defaultValue={nameOf(layer)}
                  aria-label={t('whiteboards.layers.name')}
                  onFocus={(e) => e.target.select()}
                  onBlur={(e) => {
                    set(layer.id, { name: e.target.value.trim() || nameOf(layer) })
                    setRenaming(null)
                  }}
                  onKeyDown={(e) => {
                    if (e.key === 'Enter') e.currentTarget.blur()
                    if (e.key === 'Escape') setRenaming(null)
                  }}
                />
              ) : (
                <span
                  className="min-w-0 flex-1 truncate text-sm"
                  onDoubleClick={() => layer.id !== BASE_LAYER && setRenaming(layer.id)}
                  title={layer.id === BASE_LAYER ? undefined : t('whiteboards.layers.renameHint')}
                >
                  {nameOf(layer)} <Typography.Text type="secondary" className="text-xs">{counts.get(layer.id) ?? 0}</Typography.Text>
                </span>
              )}
              <Tooltip title={t(layer.hidden ? 'whiteboards.layers.show' : 'whiteboards.layers.hide')}>
                <Button type="text" size="small" icon={layer.hidden ? <EyeInvisibleOutlined /> : <EyeOutlined />} aria-label={t(layer.hidden ? 'whiteboards.layers.show' : 'whiteboards.layers.hide')} aria-pressed={!!layer.hidden} onClick={() => set(layer.id, { hidden: !layer.hidden || undefined })} />
              </Tooltip>
              <Tooltip title={t(layer.locked ? 'whiteboards.layers.unlock' : 'whiteboards.layers.lock')}>
                <Button type="text" size="small" icon={layer.locked ? <LockOutlined /> : <UnlockOutlined />} aria-label={t(layer.locked ? 'whiteboards.layers.unlock' : 'whiteboards.layers.lock')} aria-pressed={!!layer.locked} onClick={() => set(layer.id, { locked: !layer.locked || undefined })} />
              </Tooltip>
              {canMove && (
                <Tooltip title={t('whiteboards.layers.moveHere')}>
                  <Button type="text" size="small" icon={<ImportOutlined />} aria-label={t('whiteboards.layers.moveHere')} onClick={() => onMove(layer.id)} />
                </Tooltip>
              )}
              <Button type="text" size="small" icon={<ArrowUpOutlined />} aria-label={t('whiteboards.layers.up')} disabled={i === 0} onClick={() => shift(i, -1)} />
              <Button type="text" size="small" icon={<ArrowDownOutlined />} aria-label={t('whiteboards.layers.down')} disabled={i === layers.length - 1} onClick={() => shift(i, 1)} />
              <Button
                type="text"
                size="small"
                danger
                icon={<DeleteOutlined />}
                aria-label={t('whiteboards.layers.delete')}
                disabled={layer.id === BASE_LAYER}
                onClick={() => onChange(layers.filter((l) => l.id !== layer.id))}
              />
            </li>
          ))}
        </ol>
      </Radio.Group>
      <Typography.Text type="secondary" className="px-3 py-2 text-xs">{t('whiteboards.layers.hint')}</Typography.Text>
    </div>
  )
}
