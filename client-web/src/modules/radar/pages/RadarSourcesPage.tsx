import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useParams } from 'react-router-dom'
import { App, Button, Dropdown, Table, Tag, Tooltip, Typography, theme } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { ArrowLeftOutlined, EllipsisOutlined, PlusOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { toErrorMessage } from '@/lib/api/envelope'
import { timeAgo } from '@/lib/timeAgo'
import { SourceFormModal } from '../components/SourceFormModal'
import { TopicFormModal } from '../components/TopicFormModal'
import { ImportYouTubeModal } from '../components/ImportYouTubeModal'
import { useDeleteTopic, useFetchSource, useRadars, useSources, useTopics, useUnfollowSource, useUpdateSource } from '../hooks/useRadar'
import type { SourceDto, SourceStatus, TopicDto } from '../models'

const STATUS_COLOR: Record<SourceStatus, string> = { active: 'green', paused: 'default', failing: 'red' }

/** The sources a radar follows (`/radar/:radarId/sources`), with their health, and the follow dialog. */
export function RadarSourcesPage() {
  const { t, i18n } = useTranslation()
  const { token } = theme.useToken()
  const { message, modal } = App.useApp()
  const { radarId = '' } = useParams()
  const { data: radars } = useRadars()
  const { data: sources = [], isLoading } = useSources(radarId)
  const fetchSource = useFetchSource()
  const updateSource = useUpdateSource()
  const unfollow = useUnfollowSource()
  const [editing, setEditing] = useState<SourceDto | null>(null)
  const [formOpen, setFormOpen] = useState(false)
  const { data: topics = [], isLoading: topicsLoading } = useTopics(radarId)
  const deleteTopic = useDeleteTopic()
  const [editingTopic, setEditingTopic] = useState<TopicDto | null>(null)
  const [topicFormOpen, setTopicFormOpen] = useState(false)
  const [importOpen, setImportOpen] = useState(false)
  const radar = radars?.find((r) => r.id === radarId)

  function openForm(source: SourceDto | null) {
    setEditing(source)
    setFormOpen(true)
  }

  async function fetchNow(s: SourceDto) {
    try {
      const count = await fetchSource.mutateAsync(s.id)
      message.success(t('radar.fetched', { count }))
    } catch (err) {
      message.error(toErrorMessage(err, t('radar.saveError')))
    }
  }

  async function togglePaused(s: SourceDto) {
    try {
      await updateSource.mutateAsync({
        id: s.id,
        body: { radarId: s.radarId, name: s.name, filters: s.filters, delivery: s.delivery, intervalMinutes: s.intervalMinutes, paused: s.status !== 'paused' },
      })
    } catch (err) {
      message.error(toErrorMessage(err, t('radar.saveError')))
    }
  }

  function confirmUnfollow(s: SourceDto) {
    modal.confirm({
      title: t('radar.unfollowConfirm'),
      content: t('radar.unfollowHint', { name: s.name }),
      okText: t('radar.unfollow'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: async () => {
        try {
          await unfollow.mutateAsync(s.id)
        } catch (err) {
          message.error(toErrorMessage(err, t('radar.saveError')))
          throw err
        }
      },
    })
  }

  function openTopicForm(topic: TopicDto | null) {
    setEditingTopic(topic)
    setTopicFormOpen(true)
  }

  function confirmDeleteTopic(topic: TopicDto) {
    modal.confirm({
      title: t('radar.deleteTopicConfirm'),
      content: t('radar.deleteTopicHint', { query: topic.query }),
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: async () => {
        try {
          await deleteTopic.mutateAsync(topic.id)
        } catch (err) {
          message.error(toErrorMessage(err, t('radar.saveError')))
          throw err
        }
      },
    })
  }

  const topicColumns: ColumnsType<TopicDto> = [
    {
      title: t('radar.form.query'),
      key: 'query',
      render: (_, topic) => (
        <div className="flex min-w-0 flex-col">
          <span className="truncate">{topic.query}</span>
          <Typography.Text type="secondary" className="truncate text-xs">
            {`${topic.plugins.map((p) => t(`radar.plugins.${p}`, p)).join(', ')} · ${t(`radar.deliveries.${topic.delivery}`)} · ${t('radar.everyMinutes', { count: topic.intervalMinutes })}`}
          </Typography.Text>
        </div>
      ),
    },
    {
      title: t('radar.status'),
      key: 'status',
      width: 200,
      render: (_, topic) => (
        <div className="flex flex-col items-start gap-0.5">
          <Tooltip title={topic.lastError}>
            <Tag color={STATUS_COLOR[topic.status]}>{t(`radar.statuses.${topic.status}`)}</Tag>
          </Tooltip>
          <Typography.Text type="secondary" className="text-xs">
            {topic.lastFetchedAt ? t('radar.lastFetch', { when: timeAgo(topic.lastFetchedAt, i18n.language) }) : t('radar.neverFetched')}
          </Typography.Text>
        </div>
      ),
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, topic) => (
        <Dropdown
          trigger={['click']}
          placement="bottomRight"
          menu={{
            items: [
              { key: 'edit', label: t('common.edit'), onClick: () => openTopicForm(topic) },
              { type: 'divider' },
              { key: 'delete', danger: true, label: t('common.delete'), onClick: () => confirmDeleteTopic(topic) },
            ],
          }}
        >
          <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('radar.moreActions', { name: topic.query })} />
        </Dropdown>
      ),
    },
  ]

  const columns: ColumnsType<SourceDto> = [
    {
      title: t('radar.form.name'),
      key: 'name',
      render: (_, s) => (
        <div className="flex min-w-0 items-center gap-2">
          {s.iconUrl && <img src={s.iconUrl} alt="" onError={(e) => (e.currentTarget.style.display = 'none')} className="h-5 w-5 shrink-0 rounded-sm" />}
          <div className="flex min-w-0 flex-col">
            <span className="truncate">{s.name}</span>
            <Typography.Text type="secondary" className="truncate text-xs">
              {`${t(`radar.plugins.${s.plugin}`, s.plugin)} · ${t(`radar.deliveries.${s.delivery}`)} · ${t('radar.everyMinutes', { count: s.intervalMinutes })}`}
            </Typography.Text>
          </div>
        </div>
      ),
    },
    {
      title: t('radar.status'),
      key: 'status',
      width: 200,
      render: (_, s) => (
        <div className="flex flex-col items-start gap-0.5">
          <Tooltip title={s.lastError}>
            <Tag color={STATUS_COLOR[s.status]}>{t(`radar.statuses.${s.status}`)}</Tag>
          </Tooltip>
          <Typography.Text type="secondary" className="text-xs">
            {s.lastFetchedAt ? t('radar.lastFetch', { when: timeAgo(s.lastFetchedAt, i18n.language) }) : t('radar.neverFetched')}
          </Typography.Text>
        </div>
      ),
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, s) => (
        <Dropdown
          trigger={['click']}
          placement="bottomRight"
          menu={{
            items: [
              { key: 'edit', label: t('common.edit'), onClick: () => openForm(s) },
              { key: 'fetch', label: t('radar.fetchNow'), onClick: () => fetchNow(s) },
              { key: 'pause', label: t(s.status === 'paused' ? 'radar.resume' : 'radar.pause'), onClick: () => togglePaused(s) },
              { type: 'divider' },
              { key: 'unfollow', danger: true, label: t('radar.unfollow'), onClick: () => confirmUnfollow(s) },
            ],
          }}
        >
          <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('radar.moreActions', { name: s.name })} />
        </Dropdown>
      ),
    },
  ]

  return (
    <div className="mx-auto flex w-full min-w-0 max-w-5xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="flex items-start gap-2">
          <Link to={`/radar/${radarId}`}>
            <Button type="text" icon={<ArrowLeftOutlined />} aria-label={t('common.back')} />
          </Link>
          <PageHeading title={t('radar.sourcesOf', { name: radar?.name ?? '' })} description={t('radar.sourcesSubtitle')} />
        </div>
        <div className="flex gap-2">
          <Button onClick={() => setImportOpen(true)}>{t('radar.importYouTube')}</Button>
          <Button type="primary" icon={<PlusOutlined />} onClick={() => openForm(null)}>
            {t('radar.follow')}
          </Button>
        </div>
      </div>

      <div className="overflow-hidden rounded-xl" style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}>
        <Table
          rowKey="id"
          loading={isLoading}
          dataSource={sources}
          columns={columns}
          tableLayout="fixed"
          size="middle"
          pagination={false}
          locale={{ emptyText: t('radar.emptySources') }}
        />
      </div>

      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="flex min-w-0 flex-col">
          <Typography.Title level={5} className="!m-0">
            {t('radar.topics')}
          </Typography.Title>
          <Typography.Text type="secondary">{t('radar.topicsSubtitle')}</Typography.Text>
        </div>
        <Button icon={<PlusOutlined />} onClick={() => openTopicForm(null)}>
          {t('radar.addTopic')}
        </Button>
      </div>
      <div className="overflow-hidden rounded-xl" style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}>
        <Table
          rowKey="id"
          loading={topicsLoading}
          dataSource={topics}
          columns={topicColumns}
          tableLayout="fixed"
          size="middle"
          pagination={false}
          locale={{ emptyText: t('radar.emptyTopics') }}
        />
      </div>

      <SourceFormModal open={formOpen} radarId={radarId} source={editing} onClose={() => setFormOpen(false)} />
      <ImportYouTubeModal open={importOpen} radarId={radarId} onClose={() => setImportOpen(false)} />
      <TopicFormModal open={topicFormOpen} radarId={radarId} topic={editingTopic} onClose={() => setTopicFormOpen(false)} />
    </div>
  )
}
