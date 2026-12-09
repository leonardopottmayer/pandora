import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Divider, Input, Popover, Select, Tooltip, Typography } from 'antd'
import { AimOutlined, CopyOutlined, DisconnectOutlined, LinkOutlined } from '@ant-design/icons'
import { BASE_LAYER, type BoardItem, type BoardLayer } from '../engine/model'

interface Props {
  /** The selected items that take a link (not connectors or groups). */
  items: BoardItem[]
  layers: BoardLayer[]
  /** The layer every selected item is on, or null when they differ. */
  layer: string | null
  onLink: (link: string) => void
  onPickItem: () => void
  onCopyLink?: () => void
  onLayer: (id: string) => void
}

const URL_PATTERN = /^(https?:\/\/|mailto:).+/i

/**
 * The selection's link and layer (W5 D2, D3): a URL, a link to another item (picked on the board), copying a link to
 * this item, and moving it to a layer.
 */
export function ItemLinkButton({ items, layers, layer, onLink, onPickItem, onCopyLink, onLayer }: Props) {
  const { t } = useTranslation()
  const current = items.length === 1 && typeof items[0].link === 'string' ? (items[0].link as string) : ''
  const [url, setUrl] = useState(current.startsWith('item:') ? '' : current)
  const [open, setOpen] = useState(false)
  const valid = URL_PATTERN.test(url.trim())

  const content = (
    <div className="flex w-72 flex-col gap-2" onPointerDown={(e) => e.stopPropagation()}>
      {items.length > 0 && (
        <>
          <Input
            size="small"
            value={url}
            placeholder="https://"
            aria-label={t('whiteboards.link.url')}
            status={url && !valid ? 'error' : undefined}
            onChange={(e) => setUrl(e.target.value)}
            onPressEnter={() => {
              if (!valid) return
              onLink(url.trim())
              setOpen(false)
            }}
          />
          {current.startsWith('item:') && <Typography.Text type="secondary" className="text-xs">{t('whiteboards.link.toItem')}</Typography.Text>}
          <div className="flex flex-wrap gap-1">
            <Button size="small" disabled={!valid} onClick={() => { onLink(url.trim()); setOpen(false) }}>{t('whiteboards.link.set')}</Button>
            <Button size="small" icon={<AimOutlined />} onClick={() => { setOpen(false); onPickItem() }}>{t('whiteboards.link.pick')}</Button>
            {current && <Button size="small" icon={<DisconnectOutlined />} onClick={() => { onLink(''); setUrl(''); setOpen(false) }}>{t('whiteboards.link.remove')}</Button>}
          </div>
        </>
      )}
      {onCopyLink && <Button size="small" icon={<CopyOutlined />} onClick={() => { onCopyLink(); setOpen(false) }}>{t('whiteboards.link.copy')}</Button>}
      <Divider className="!my-1" />
      <Typography.Text type="secondary" className="text-xs">{t('whiteboards.layers.moveTo')}</Typography.Text>
      <Select
        size="small"
        value={layer ?? undefined}
        placeholder={t('whiteboards.layers.mixed')}
        aria-label={t('whiteboards.layers.moveTo')}
        options={layers.map((l) => ({ value: l.id, label: l.id === BASE_LAYER ? t('whiteboards.layers.base') : l.name }))}
        onChange={(id) => onLayer(id)}
      />
    </div>
  )

  return (
    <Popover trigger="click" open={open} onOpenChange={setOpen} content={content}>
      <Tooltip title={t('whiteboards.link.title')}>
        <Button type={current ? 'primary' : 'text'} size="small" icon={<LinkOutlined />} aria-label={t('whiteboards.link.title')} />
      </Tooltip>
    </Popover>
  )
}
