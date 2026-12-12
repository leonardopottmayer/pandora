import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Input, Popover, Select, Tooltip } from 'antd'
import { LinkOutlined } from '@ant-design/icons'
import { linkOf } from './text/extensions'

export interface LinkTarget {
  /** The selected item's link, if it has one. */
  value?: string
  /** The board's frames, which an item can link to. */
  frames: { id: string; title: string }[]
  /** Sets the link; undefined takes it out. */
  onChange: (link: string | undefined) => void
}

/** The style bar's link button: an address typed, or a frame of the board picked. */
export function LinkButton({ value, frames, onChange }: LinkTarget) {
  const { t } = useTranslation()
  const [open, setOpen] = useState(false)
  const [typed, setTyped] = useState('')
  const frame = value?.startsWith('item:') ? value.slice(5) : undefined
  const address = linkOf(typed)
  const label = t('whiteboards.link.title')
  const set = (link: string | undefined) => {
    onChange(link)
    setOpen(false)
  }
  return (
    <Popover
      open={open}
      onOpenChange={(next) => {
        setOpen(next)
        if (next) setTyped(value && !frame ? value : '')
      }}
      trigger="click"
      destroyOnHidden
      content={
        <div className="flex w-72 flex-col gap-2">
          <Input.Search
            size="small"
            placeholder={t('whiteboards.link.address')}
            value={typed}
            status={typed && !address ? 'error' : undefined}
            enterButton={t('common.save')}
            onChange={(e) => setTyped(e.target.value)}
            onSearch={() => address && set(address)}
          />
          {frames.length > 0 && (
            <Select
              size="small"
              showSearch
              optionFilterProp="label"
              placeholder={t('whiteboards.link.frame')}
              value={frame}
              options={frames.map((f) => ({ value: f.id, label: f.title || t('whiteboards.link.untitled') }))}
              onChange={(id: string) => set(`item:${id}`)}
            />
          )}
          {value && (
            <Button size="small" danger onClick={() => set(undefined)}>
              {t('whiteboards.link.remove')}
            </Button>
          )}
        </div>
      }
    >
      <Tooltip title={open ? null : label}>
        <Button type={value ? 'primary' : 'text'} size="small" icon={<LinkOutlined />} aria-label={label} aria-pressed={!!value} />
      </Tooltip>
    </Popover>
  )
}
