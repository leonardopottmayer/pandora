import { useEffect, useMemo, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Tree, Typography, theme } from 'antd'
import type { DataNode } from 'antd/es/tree'
import { CloseOutlined } from '@ant-design/icons'
import type { Engine } from '../engine/Engine'
import { plainText, type BoardItem } from '../engine/model'
import type { ListNode } from '../engine/order'
import { textOf } from '../engine/order'
import { shapeLabel } from '../lib/shapeLabel'

interface Props {
  engine: Engine
  /** Changes whenever the board does: the list reads it again. */
  version: number
  selection: string[]
  onClose: () => void
}

const HIDDEN = 'hidden-layers'

/**
 * The board as a list (W5 D4), in reading order: frames in presenting order with what they hold, then the rest; a
 * connector under the item it starts from; a hidden layer's items greyed in a group of their own. A row selects its
 * item and brings it into view. A tree for screen readers and the keyboard; virtual, so 5,000 items scroll smoothly.
 */
export function ListPanel({ engine, version, selection, onClose }: Props) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const body = useRef<HTMLDivElement>(null)
  const [height, setHeight] = useState(400)

  useEffect(() => {
    const el = body.current
    if (!el) return
    const observer = new ResizeObserver(() => setHeight(el.clientHeight))
    observer.observe(el)
    return () => observer.disconnect()
  }, [])

  const { data, keys } = useMemo(() => {
    void version
    const label = (item: BoardItem): string => {
      const kind =
        item.type === 'shape' && typeof item.shape === 'string' ? shapeLabel(t, item.shape)
          : t(`whiteboards.list.types.${item.type}`, { defaultValue: item.type })
      if (item.type === 'connector') {
        const end = (side: 'from' | 'to') => {
          const at = (item[side] as { item?: string } | undefined)?.item
          const other = at ? engine.item(at) : undefined
          return other ? firstLine(textOf(other)) || t(`whiteboards.list.types.${other.type}`, { defaultValue: other.type }) : '·'
        }
        const text = firstLine(plainText(item.label))
        return `${end('from')} → ${end('to')}${text ? ` (${text})` : ''}`
      }
      const text = firstLine(textOf(item)) || (item.type === 'icon' ? String(item.icon ?? '') : '') || (item.type === 'image' ? String(item.name ?? '') : '')
      return text ? `${kind} · ${text}` : kind
    }
    const all: string[] = []
    const toData = (nodes: ListNode[], disabled: boolean): DataNode[] =>
      nodes.map(({ item, children }) => {
        all.push(item.id)
        return { key: item.id, title: label(item), disabled, children: children.length ? toData(children, disabled) : undefined }
      })
    const { shown, hidden } = engine.readingOrder()
    const tree = toData(shown, false)
    if (hidden.length) tree.push({ key: HIDDEN, title: t('whiteboards.list.hidden'), selectable: false, children: toData(hidden, true) })
    return { data: tree, keys: all }
  }, [engine, version, t])

  return (
    <div
      className="absolute bottom-16 right-4 top-4 z-10 flex w-80 flex-col overflow-hidden rounded-lg"
      style={{ background: token.colorBgElevated, boxShadow: token.boxShadowSecondary }}
      aria-label={t('whiteboards.list.title')}
      onPointerDown={(e) => e.stopPropagation()}
    >
      <div className="flex items-center justify-between px-3 py-2" style={{ borderBottom: `1px solid ${token.colorBorderSecondary}` }}>
        <Typography.Text strong>{t('whiteboards.list.title')}</Typography.Text>
        <Button type="text" size="small" icon={<CloseOutlined />} aria-label={t('common.close')} onClick={onClose} />
      </div>
      <div ref={body} className="min-h-0 flex-1 p-1">
        {keys.length === 0 ? (
          <Typography.Text type="secondary" className="p-2 text-sm">{t('whiteboards.list.empty')}</Typography.Text>
        ) : (
          <Tree
            blockNode
            virtual
            height={height}
            defaultExpandAll
            treeData={data}
            selectedKeys={selection}
            aria-label={t('whiteboards.list.title')}
            onSelect={(_, { node }) => {
              if (typeof node.key === 'string' && node.key !== HIDDEN) engine.showItem(node.key)
            }}
          />
        )}
      </div>
    </div>
  )
}

const firstLine = (text: string) => text.split('\n').find((line) => line.trim())?.trim().slice(0, 80) ?? ''
