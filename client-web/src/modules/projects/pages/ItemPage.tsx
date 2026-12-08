import { Link, useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Result, Skeleton, Tabs, Typography } from 'antd'
import { ArrowLeftOutlined } from '@ant-design/icons'
import { useItem, useItems, useProject } from '../hooks/useProjects'
import { useOpenItem } from '../hooks/useOpenItem'
import { processLookup } from '../lib/process'
import { ItemTypeMark, StateLabel } from '../components/ProcessMarks'
import { ItemDetailsTab } from '../components/ItemDetailsTab'
import { ItemDiscussionTab } from '../components/ItemDiscussionTab'
import { ItemAttachmentsTab } from '../components/ItemAttachmentsTab'
import { ItemHistoryTab } from '../components/ItemHistoryTab'
import { ItemLinksTab } from '../components/ItemLinksTab'
import { ProjectPicker } from '../components/ProjectPicker'

/** `projects/:key/items/:itemKey`: one work item on its own page, its content beside its fields. */
export function ItemPage() {
  const { key = '', itemKey = '' } = useParams()
  const { t } = useTranslation()
  const openItem = useOpenItem()
  const { data: detail } = useProject(key)
  const { data: items = [] } = useItems(key)
  const { data: item, isLoading, isError } = useItem(itemKey)

  if (isError) return <Result status="404" title={t('projects.items.notFound')} extra={<Link to={`/projects/${key}/items`}>{t('projects.nav.items')}</Link>} />
  if (isLoading || !item || !detail) return <Skeleton active />

  const lookup = processLookup(detail)
  const readOnly = detail.project.role === 'reader'
  const children = items.filter((i) => i.parentId === item.id)

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="flex flex-col gap-1">
          <Typography.Text type="secondary" className="flex flex-wrap items-center gap-2 text-sm">
            <Link to={`/projects/${key}/items`}>
              <ArrowLeftOutlined /> {t('projects.itemPage.back')}
            </Link>
            {item.parentKey && (
              <>
                <span>/</span>
                <Typography.Link onClick={() => openItem(item.parentKey!)}>{item.parentKey}</Typography.Link>
              </>
            )}
          </Typography.Text>
          <span className="flex items-center gap-2">
            <ItemTypeMark type={lookup.typeOf(item)} />
            <Typography.Text type="secondary" className="tabular-nums">{item.key}</Typography.Text>
            <StateLabel state={lookup.stateOf(item)} />
          </span>
        </div>
        <ProjectPicker />
      </div>

      <ItemDetailsTab
        key={item.key}
        item={item}
        detail={detail}
        items={items}
        readOnly={readOnly}
        below={
          <div className="flex flex-col gap-4">
            {children.length > 0 && (
              <div className="flex flex-col gap-1">
                <Typography.Text strong>{t('projects.itemPage.children')}</Typography.Text>
                {children.map((c) => (
                  <Typography.Link key={c.id} onClick={() => openItem(c.key)} className="flex items-center gap-2">
                    <ItemTypeMark type={lookup.typeOf(c)} />
                    <span className="tabular-nums">{c.key}</span> · {c.title}
                    <StateLabel state={lookup.stateOf(c)} />
                  </Typography.Link>
                ))}
              </div>
            )}
            <Tabs
              items={[
                { key: 'discussion', label: t('projects.tabs.discussion'), children: <ItemDiscussionTab itemKey={item.key} isAdmin={detail.project.role === 'admin'} readOnly={readOnly} /> },
                { key: 'history', label: t('projects.tabs.history'), children: <ItemHistoryTab itemKey={item.key} fields={detail.fields} /> },
                { key: 'links', label: t('projects.tabs.links'), children: <ItemLinksTab itemKey={item.key} detail={detail} items={items} readOnly={readOnly} onOpen={openItem} /> },
                { key: 'attachments', label: t('projects.tabs.attachments'), children: <ItemAttachmentsTab itemKey={item.key} readOnly={readOnly} /> },
              ]}
            />
          </div>
        }
      />
    </div>
  )
}
