import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Input, Typography, theme } from 'antd'
import { CloseOutlined, HolderOutlined } from '@ant-design/icons'
import type { BoardItem } from '../engine/model'

interface Props {
  /** The frames in presenting order. */
  frames: BoardItem[]
  onOrder: (ids: string[]) => void
  onShow: (id: string) => void
  onRename: (id: string, title: string) => void
  onClose: () => void
}

const titleOf = (frame: BoardItem) => (typeof frame.title === 'string' ? frame.title : '')

/** The board's frames in presenting order (spec Q6): drag to reorder, click to go to one, double-click to rename. */
export function FramesPanel({ frames, onOrder, onShow, onRename, onClose }: Props) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const [dragging, setDragging] = useState<string | null>(null)
  const [over, setOver] = useState<number | null>(null)
  const [renaming, setRenaming] = useState<string | null>(null)

  function drop(index: number) {
    if (!dragging) return
    const ids = frames.map((f) => f.id).filter((id) => id !== dragging)
    const from = frames.findIndex((f) => f.id === dragging)
    ids.splice(index > from ? index - 1 : index, 0, dragging)
    setDragging(null)
    setOver(null)
    onOrder(ids)
  }

  return (
    <div
      className="absolute bottom-16 right-4 top-4 z-10 flex w-64 flex-col overflow-hidden rounded-lg"
      style={{ background: token.colorBgElevated, boxShadow: token.boxShadowSecondary }}
      aria-label={t('whiteboards.frames.title')}
    >
      <div className="flex items-center justify-between px-3 py-2" style={{ borderBottom: `1px solid ${token.colorBorderSecondary}` }}>
        <Typography.Text strong>{t('whiteboards.frames.title')}</Typography.Text>
        <Button type="text" size="small" icon={<CloseOutlined />} aria-label={t('common.close')} onClick={onClose} />
      </div>
      {frames.length === 0 && <Typography.Text type="secondary" className="p-3 text-sm">{t('whiteboards.frames.empty')}</Typography.Text>}
      <ol className="m-0 flex-1 list-none overflow-y-auto p-1" onDragLeave={() => setOver(null)}>
        {frames.map((frame, i) => (
          <li
            key={frame.id}
            draggable={renaming !== frame.id}
            onDragStart={(e) => {
              e.dataTransfer.effectAllowed = 'move'
              setDragging(frame.id)
            }}
            onDragEnd={() => {
              setDragging(null)
              setOver(null)
            }}
            onDragOver={(e) => {
              e.preventDefault()
              const r = e.currentTarget.getBoundingClientRect()
              setOver(e.clientY > r.top + r.height / 2 ? i + 1 : i)
            }}
            onDrop={(e) => {
              e.preventDefault()
              drop(over ?? i)
            }}
            className="flex cursor-pointer items-center gap-2 rounded px-2 py-1.5"
            style={{
              opacity: dragging === frame.id ? 0.4 : 1,
              boxShadow: over === i ? `inset 0 2px 0 ${token.colorPrimary}` : over === i + 1 && i === frames.length - 1 ? `inset 0 -2px 0 ${token.colorPrimary}` : undefined,
            }}
            onClick={() => onShow(frame.id)}
            onDoubleClick={() => setRenaming(frame.id)}
          >
            <HolderOutlined style={{ color: token.colorTextTertiary, cursor: 'grab' }} />
            <Typography.Text type="secondary" className="w-5 shrink-0 text-xs">{i + 1}</Typography.Text>
            {renaming === frame.id ? (
              <Input
                autoFocus
                size="small"
                maxLength={200}
                defaultValue={titleOf(frame)}
                aria-label={t('whiteboards.frame.title')}
                onClick={(e) => e.stopPropagation()}
                onBlur={(e) => {
                  onRename(frame.id, e.target.value.trim() || titleOf(frame))
                  setRenaming(null)
                }}
                onKeyDown={(e) => {
                  if (e.key === 'Enter') e.currentTarget.blur()
                  if (e.key === 'Escape') setRenaming(null)
                }}
              />
            ) : (
              <span className="min-w-0 flex-1 truncate text-sm">{titleOf(frame) || t('whiteboards.frames.untitled')}</span>
            )}
          </li>
        ))}
      </ol>
      <Typography.Text type="secondary" className="px-3 py-2 text-xs">{t('whiteboards.frames.hint')}</Typography.Text>
    </div>
  )
}
