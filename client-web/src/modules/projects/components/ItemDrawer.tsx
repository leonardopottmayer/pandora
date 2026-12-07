import { useTranslation } from 'react-i18next'
import { Drawer, Grid, Result, Skeleton, Tabs, Typography } from 'antd'
import type { ProjectDetailDto, WorkItemSummaryDto } from '../models'
import { useItem } from '../hooks/useProjects'
import { processLookup } from '../lib/process'
import { ItemTypeMark } from './ProcessMarks'
import { ItemDetailsTab } from './ItemDetailsTab'
import { ItemDiscussionTab } from './ItemDiscussionTab'
import { ItemAttachmentsTab } from './ItemAttachmentsTab'
import { ItemHistoryTab } from './ItemHistoryTab'
import { ItemLinksTab } from './ItemLinksTab'

interface ItemDrawerProps {
  itemKey: string | null
  detail: ProjectDetailDto
  items: WorkItemSummaryDto[]
  onClose: () => void
  onOpen: (key: string) => void
}

/** One work item beside the tree: its fields, discussion, files, links and history. */
export function ItemDrawer({ itemKey, detail, items, onClose, onOpen }: ItemDrawerProps) {
  const { t } = useTranslation()
  const screens = Grid.useBreakpoint()
  const { data: item, isLoading, isError } = useItem(itemKey)
  const lookup = processLookup(detail)
  const readOnly = detail.project.role === 'reader'
  const children = item ? items.filter((i) => i.parentId === item.id) : []

  return (
    <Drawer
      open={!!itemKey}
      onClose={onClose}
      size={screens.lg ? 760 : '100%'}
      destroyOnHidden
      title={
        item && (
          <span className="flex min-w-0 items-center gap-2">
            <ItemTypeMark type={lookup.typeOf(item)} />
            <Typography.Text type="secondary" className="shrink-0 tabular-nums">{item.key}</Typography.Text>
            <span className="truncate">{item.title}</span>
          </span>
        )
      }
    >
      {isError ? (
        <Result status="404" title={t('projects.items.notFound')} />
      ) : isLoading || !item ? (
        <Skeleton active />
      ) : (
        <Tabs
          items={[
            {
              key: 'details',
              label: t('projects.tabs.details'),
              children: (
                <div className="flex flex-col gap-4">
                  {item.parentKey && (
                    <Typography.Text type="secondary">
                      {t('projects.items.parent')}: <Typography.Link onClick={() => onOpen(item.parentKey!)}>{item.parentKey}</Typography.Link>
                    </Typography.Text>
                  )}
                  <ItemDetailsTab item={item} detail={detail} items={items} readOnly={readOnly} />
                  {children.length > 0 && (
                    <div className="flex flex-col gap-1">
                      <Typography.Text strong>{t('projects.items.children')}</Typography.Text>
                      {children.map((c) => (
                        <Typography.Link key={c.id} onClick={() => onOpen(c.key)}>
                          {c.key} · {c.title}
                        </Typography.Link>
                      ))}
                    </div>
                  )}
                </div>
              ),
            },
            { key: 'discussion', label: t('projects.tabs.discussion'), children: <ItemDiscussionTab itemKey={item.key} isAdmin={detail.project.role === 'admin'} readOnly={readOnly} /> },
            { key: 'attachments', label: t('projects.tabs.attachments'), children: <ItemAttachmentsTab itemKey={item.key} readOnly={readOnly} /> },
            { key: 'links', label: t('projects.tabs.links'), children: <ItemLinksTab itemKey={item.key} detail={detail} items={items} readOnly={readOnly} onOpen={onOpen} /> },
            { key: 'history', label: t('projects.tabs.history'), children: <ItemHistoryTab itemKey={item.key} fields={detail.fields} /> },
          ]}
        />
      )}
    </Drawer>
  )
}
