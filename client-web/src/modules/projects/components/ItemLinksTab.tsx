import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Button, Empty, Select, Space, Spin, Typography } from 'antd'
import { CloseOutlined, PlusOutlined } from '@ant-design/icons'
import { toErrorMessage } from '@/lib/api/envelope'
import { LINK_KINDS, type ItemLinkDto, type LinkKind, type ProjectDetailDto, type WorkItemSummaryDto } from '../models'
import { useAddLink, useLinks, useRemoveLink } from '../hooks/useProjects'
import { processLookup } from '../lib/process'
import { ItemTypeMark, StateLabel } from './ProcessMarks'

interface ItemLinksTabProps {
  itemKey: string
  detail: ProjectDetailDto
  items: WorkItemSummaryDto[]
  readOnly: boolean
  onOpen: (key: string) => void
}

/** The item's links grouped by label ("blocks", "blocked by"); add one by kind and item, remove from the row. */
export function ItemLinksTab({ itemKey, detail, items, readOnly, onOpen }: ItemLinksTabProps) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const { data: links = [], isLoading } = useLinks(itemKey)
  const add = useAddLink()
  const remove = useRemoveLink()
  const [kind, setKind] = useState<LinkKind>('related')
  const [target, setTarget] = useState<string | undefined>()
  const lookup = processLookup(detail)
  const groups = new Map<string, ItemLinkDto[]>()
  // Grouped by the translated relation as seen from this item ("blocked by" for an incoming "blocks").
  const inverse: Record<LinkKind, string> = { related: 'related', blocks: 'blocked-by', duplicates: 'duplicated-by', predecessor: 'successor' }
  for (const l of links) {
    const label = t(`projects.links.relations.${l.direction === 'incoming' ? inverse[l.kind as LinkKind] : l.kind}`, { defaultValue: l.label })
    groups.set(label, [...(groups.get(label) ?? []), l])
  }

  async function addLink() {
    if (!target) return
    try {
      await add.mutateAsync({ key: itemKey, kind, targetKey: target })
      message.success(t('projects.links.added'))
      setTarget(undefined)
    } catch (err) {
      message.error(toErrorMessage(err, t('projects.links.saveError')))
    }
  }

  async function removeLink(link: ItemLinkDto) {
    // An incoming link is stored on the other item: remove it from there.
    const [from, to] = link.direction === 'outgoing' ? [itemKey, link.item.key] : [link.item.key, itemKey]
    try {
      await remove.mutateAsync({ key: from, kind: link.kind, targetKey: to })
      message.success(t('projects.links.removed'))
    } catch (err) {
      message.error(toErrorMessage(err, t('projects.links.saveError')))
    }
  }

  return (
    <div className="flex flex-col gap-4">
      {!readOnly && (
        <Space.Compact className="w-full">
          <Select
            className="w-40 shrink-0"
            aria-label={t('projects.links.kind')}
            value={kind}
            onChange={setKind}
            options={LINK_KINDS.map((k) => ({ value: k, label: t(`projects.links.kinds.${k}`) }))}
          />
          <Select
            className="min-w-0 flex-1"
            aria-label={t('projects.links.target')}
            placeholder={t('projects.links.targetPlaceholder')}
            showSearch={{ optionFilterProp: 'label' }}
            value={target}
            onChange={setTarget}
            options={items.filter((i) => i.key !== itemKey).map((i) => ({ value: i.key, label: `${i.key} · ${i.title}` }))}
          />
          <Button icon={<PlusOutlined />} loading={add.isPending} disabled={!target} onClick={() => void addLink()}>
            {t('projects.links.add')}
          </Button>
        </Space.Compact>
      )}
      {isLoading ? (
        <Spin size="small" />
      ) : links.length === 0 ? (
        <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={t('projects.links.empty')} />
      ) : (
        [...groups].map(([label, list]) => (
          <div key={label} className="flex flex-col gap-1">
            <Typography.Text type="secondary" className="text-xs font-semibold uppercase tracking-wider">
              {label}
            </Typography.Text>
            {list.map((link) => (
              <div key={`${link.kind}:${link.direction}:${link.item.id}`} className="flex min-w-0 items-center gap-2">
                <ItemTypeMark type={lookup.typeOf(link.item)} />
                <Typography.Link className="shrink-0 tabular-nums" onClick={() => onOpen(link.item.key)}>
                  {link.item.key}
                </Typography.Link>
                <span className="min-w-0 flex-1 truncate">{link.item.title}</span>
                <StateLabel state={lookup.stateOf(link.item)} />
                {!readOnly && (
                  <Button
                    size="small"
                    type="text"
                    icon={<CloseOutlined />}
                    aria-label={t('projects.links.remove', { key: link.item.key })}
                    onClick={() => void removeLink(link)}
                  />
                )}
              </div>
            ))}
          </div>
        ))
      )}
    </div>
  )
}
