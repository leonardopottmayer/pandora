import { useState } from 'react'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { App, Button, Dropdown, Input, Result, Select, Skeleton, Space, Table, Typography, theme } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { EllipsisOutlined, PlusOutlined, SearchOutlined, SettingOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { toErrorMessage } from '@/lib/api/envelope'
import type { WorkItemSummaryDto } from '../models'
import { useDeleteItem, useItems, useProject } from '../hooks/useProjects'
import { buildTree, type ItemNode } from '../lib/tree'
import { processLookup } from '../lib/process'
import { ItemTypeMark, StateLabel } from '../components/ProcessMarks'
import { ItemFormModal } from '../components/ItemFormModal'
import { ItemDrawer } from '../components/ItemDrawer'
import { ProjectViews } from '../components/ProjectViews'

/** A project's items as a tree (epic › feature › story › task); a row opens the item in a drawer. */
export function ProjectPage() {
  const { key = '' } = useParams()
  const { t } = useTranslation()
  const { message, modal } = App.useApp()
  const { token } = theme.useToken()
  const [params, setParams] = useSearchParams()
  const openKey = params.get('item')
  const { data: detail, isLoading, isError } = useProject(key)
  const { data: items = [], isLoading: itemsLoading } = useItems(key)
  const remove = useDeleteItem()
  const [search, setSearch] = useState('')
  const [typeFilter, setTypeFilter] = useState<string[]>([])
  const [creating, setCreating] = useState<{ parent: WorkItemSummaryDto | null } | null>(null)
  const [scrollEl, setScrollEl] = useState<HTMLDivElement | null>(null)

  const lookup = processLookup(detail)
  const canWrite = detail?.project.role !== 'reader'
  const query = search.trim().toLowerCase()
  const filtered = items.filter(
    (i) =>
      (typeFilter.length === 0 || typeFilter.includes(i.itemTypeId)) &&
      (!query || i.title.toLowerCase().includes(query) || i.key.toLowerCase() === query),
  )
  const tree = buildTree(filtered)

  const openItem = (itemKey: string | null) =>
    setParams((p) => {
      if (itemKey) p.set('item', itemKey)
      else p.delete('item')
      return p
    })

  function confirmDelete(item: WorkItemSummaryDto) {
    modal.confirm({
      title: t('projects.items.deleteConfirm'),
      content: `${item.key} · ${item.title}`,
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: async () => {
        try {
          await remove.mutateAsync(item.key)
          message.success(t('projects.items.deleted'))
        } catch (err) {
          message.error(toErrorMessage(err, t('projects.items.deleteError')))
        }
      },
    })
  }

  if (isError) return <Result status="404" title={t('projects.projects.notFound')} extra={<Link to="/projects">{t('nav.projects')}</Link>} />
  if (isLoading || !detail) return <Skeleton active />

  const columns: ColumnsType<ItemNode> = [
    {
      title: t('projects.items.title'),
      key: 'title',
      render: (_, item) => (
        // Inline, so the tree's indent and expand button share the line and a long title wraps under them.
        <span>
          <span className="mr-2 whitespace-nowrap">
            <ItemTypeMark type={lookup.typeOf(item)} />
            <Typography.Text type="secondary" className="ml-2 tabular-nums">{item.key}</Typography.Text>
          </span>
          <span className="inline-block max-w-full">{item.title}</span>
        </span>
      ),
    },
    { title: t('projects.items.state'), key: 'state', width: 120, render: (_, item) => <StateLabel state={lookup.stateOf(item)} /> },
    {
      title: t('projects.items.priority'),
      dataIndex: 'priority',
      width: 90,
      align: 'right',
      responsive: ['md'],
      render: (p: number | null) => (p ? <span className="tabular-nums">{p}</span> : '—'),
    },
    {
      title: t('projects.items.storyPoints'),
      dataIndex: 'storyPoints',
      width: 90,
      align: 'right',
      responsive: ['md'],
      render: (v: number | null) => (v != null ? <span className="tabular-nums">{v}</span> : '—'),
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, item) =>
        canWrite && (
          <span onClick={(e) => e.stopPropagation()}>
            <Dropdown
              trigger={['click']}
              placement="bottomRight"
              menu={{
                items: [
                  { key: 'child', label: t('projects.items.addChild'), onClick: () => setCreating({ parent: item }) },
                  { type: 'divider' as const },
                  { key: 'delete', danger: true, label: t('common.delete'), onClick: () => confirmDelete(item) },
                ],
              }}
            >
              <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('projects.items.moreActions', { name: item.key })} />
            </Dropdown>
          </span>
        ),
    },
  ]

  return (
    <div className="flex flex-col gap-6 lg:h-[calc(100dvh-112px)]">
      <div className="flex shrink-0 flex-wrap items-start justify-between gap-3">
        <div className="flex flex-col gap-3">
          <PageHeading title={detail.project.name} description={[detail.project.key, detail.project.description].filter(Boolean).join(' · ')} />
          <ProjectViews projectKey={key} current="items" />
        </div>
        <Space wrap>
          {detail.project.role === 'admin' && (
            <Link to={`/projects/${key}/settings/process`}>
              <Button icon={<SettingOutlined />}>{t('projects.process.title')}</Button>
            </Link>
          )}
          {canWrite && (
            <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating({ parent: null })}>
              {t('projects.items.new')}
            </Button>
          )}
        </Space>
      </div>

      <div className="flex shrink-0 flex-wrap gap-3">
        <Input
          allowClear
          className="w-full sm:w-64"
          prefix={<SearchOutlined />}
          placeholder={t('projects.items.search')}
          value={search}
          onChange={(e) => setSearch(e.target.value)}
        />
        <Select
          mode="multiple"
          allowClear
          className="w-full sm:w-64"
          placeholder={t('projects.items.allTypes')}
          value={typeFilter}
          onChange={setTypeFilter}
          options={detail.types.map((type) => ({ value: type.id, label: type.name }))}
        />
      </div>

      <div
        className="flex min-h-0 flex-1 flex-col overflow-hidden rounded-xl"
        style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}
      >
        <div ref={setScrollEl} className="min-h-0 flex-1 overflow-auto">
          <Table
            rowKey="id"
            tableLayout="fixed"
            size="middle"
            loading={itemsLoading}
            dataSource={tree}
            columns={columns}
            pagination={false}
            sticky={scrollEl ? { getContainer: () => scrollEl } : undefined}
            expandable={{ defaultExpandAllRows: true }}
            // The tree keeps its rows open after the first load too.
            key={itemsLoading ? 'loading' : 'ready'}
            onRow={(item) => ({ onClick: () => openItem(item.key), className: 'cursor-pointer' })}
            locale={{ emptyText: t(items.length ? 'projects.items.noMatch' : 'projects.items.empty') }}
          />
        </div>
        <div className="shrink-0 border-x-0 border-b-0 border-t border-solid px-4 py-2 text-xs" style={{ borderColor: token.colorBorderSecondary, color: token.colorTextSecondary }}>
          {t('projects.items.count', { count: filtered.length })}
        </div>
      </div>

      <ItemFormModal
        open={!!creating}
        detail={detail}
        items={items}
        parent={creating?.parent ?? null}
        onClose={() => setCreating(null)}
        onCreated={(itemKey) => {
          setCreating(null)
          openItem(itemKey)
        }}
      />
      <ItemDrawer itemKey={openKey} detail={detail} items={items} onClose={() => openItem(null)} onOpen={openItem} />
    </div>
  )
}
