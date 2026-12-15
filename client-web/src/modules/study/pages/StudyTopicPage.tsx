import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import dayjs from 'dayjs'
import { Alert, App, Button, Dropdown, Result, Skeleton, Space, Table, Tabs, Tag, Typography, theme } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { EllipsisOutlined, PlayCircleOutlined, PlusOutlined, ThunderboltOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { toErrorMessage } from '@/lib/api/envelope'
import {
  useDeleteCard, useDeleteTopic, useMarkPagesSeen, useRemoveSource, useSetCardStatus, useSetTopicArchived, useStudyTopics, useTopicCards, useTopicSources,
} from '../hooks/useStudy'
import { cardTitle, sourcePages } from '../lib/cards'
import type { CardDto, TopicSourceDto } from '../models'
import { TopicFormModal } from '../components/TopicFormModal'
import { CardFormModal } from '../components/CardFormModal'
import { SourceFormModal } from '../components/SourceFormModal'
import { GenerateCardsModal } from '../components/GenerateCardsModal'
import { TopicSuggestionsModal } from '../components/TopicSuggestionsModal'

export function StudyTopicPage() {
  const { id = '' } = useParams()
  const { t } = useTranslation()
  const { message, modal } = App.useApp()
  const { token } = theme.useToken()
  const navigate = useNavigate()
  const topics = useStudyTopics()
  const topic = topics.data?.find((x) => x.id === id)
  const cards = useTopicCards(id)
  const sources = useTopicSources(id)
  const [editingTopic, setEditingTopic] = useState(false)
  const [cardModal, setCardModal] = useState<{ card: CardDto | null } | null>(null)
  const [addingSource, setAddingSource] = useState(false)
  const [generating, setGenerating] = useState<{ pageIds?: string[] } | null>(null)
  const [suggesting, setSuggesting] = useState(false)
  const setArchived = useSetTopicArchived()
  const deleteTopic = useDeleteTopic()
  const setStatus = useSetCardStatus()
  const deleteCard = useDeleteCard()
  const removeSource = useRemoveSource()
  const markSeen = useMarkPagesSeen()

  if (topics.isLoading) return <Skeleton active />
  if (!topic) return <Result status="404" title={t('study.topics.notFound')} extra={<Link to="/study/topics">{t('nav.studyTopics')}</Link>} />

  const pages = sourcePages(sources.data)
  const changed = pages.filter((p) => p.changed)
  const drafts = (cards.data ?? []).filter((c) => c.status === 'draft').length
  const listed = (cards.data ?? []).filter((c) => c.status !== 'draft')

  const run = async (action: () => Promise<unknown>, success: string) => {
    try {
      await action()
      message.success(t(success))
      return true
    } catch (err) {
      message.error(toErrorMessage(err, t('study.saveError')))
      return false
    }
  }

  const confirm = (title: string, content: string, onOk: () => Promise<unknown>) =>
    modal.confirm({ title, content, okText: t('common.delete'), okButtonProps: { danger: true }, cancelText: t('common.cancel'), onOk })

  const cardColumns: ColumnsType<CardDto> = [
    {
      title: t('study.cards.card'),
      key: 'title',
      render: (_, card) => (
        <div className="flex min-w-0 flex-col">
          <span className="flex items-center gap-2">
            <span className="truncate" style={card.status !== 'active' ? { color: token.colorTextTertiary } : undefined}>{cardTitle(card.content)}</span>
            {card.status !== 'active' && <Tag>{t(`study.cards.status.${card.status}`)}</Tag>}
          </span>
          <Typography.Text type="secondary" className="text-xs">
            {t(`study.kinds.${card.kind}`)}
            <span className="md:hidden">{card.dueAt && card.reps > 0 ? ` · ${dayjs(card.dueAt).format('DD/MM/YYYY')}` : ''}</span>
          </Typography.Text>
        </div>
      ),
    },
    {
      title: t('study.cards.due'),
      key: 'due',
      width: 120,
      responsive: ['md'],
      render: (_, card) => card.reps === 0 ? <Tag color="blue">{t('study.review.new')}</Tag> : card.dueAt && dayjs(card.dueAt).format('DD/MM/YYYY'),
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, card) => (
        <span onClick={(e) => e.stopPropagation()}>
          <Dropdown
            trigger={['click']}
            placement="bottomRight"
            menu={{
              items: [
                { key: 'edit', label: t('common.edit'), onClick: () => setCardModal({ card }) },
                card.status === 'active'
                  ? { key: 'suspend', label: t('study.cards.suspend'), onClick: () => run(() => setStatus.mutateAsync({ id: card.id, status: 'suspended' }), 'study.cards.saved') }
                  : { key: 'activate', label: t('study.cards.activate'), onClick: () => run(() => setStatus.mutateAsync({ id: card.id, status: 'active' }), 'study.cards.saved') },
                { type: 'divider' as const },
                {
                  key: 'delete', danger: true, label: t('common.delete'),
                  onClick: () => confirm(t('study.cards.deleteConfirm'), cardTitle(card.content), () => run(() => deleteCard.mutateAsync(card.id), 'study.cards.deleted')),
                },
              ],
            }}
          >
            <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('study.cards.moreActions', { name: cardTitle(card.content) })} />
          </Dropdown>
        </span>
      ),
    },
  ]

  const sourceColumns: ColumnsType<TopicSourceDto> = [
    {
      title: t('study.sources.source'),
      key: 'name',
      render: (_, source) => (
        <div className="flex min-w-0 flex-col">
          <span className="flex items-center gap-2">
            <span className="truncate">{source.name ?? t('study.sources.gone')}</span>
            {!source.available && <Tag color="gold">{t('study.sources.unavailable')}</Tag>}
          </span>
          <Typography.Text type="secondary" className="text-xs">
            {t(`study.sources.${source.kind}`)}
            {source.includeChildren && ` · ${t(source.kind === 'folder' ? 'study.sources.withSubfolders' : 'study.sources.withSubpages')}`}
            {source.available && ` · ${t('study.sources.pages', { count: source.pages.length })}`}
            {source.pages.some((p) => p.changed) && ` · ${t('study.sources.changedPages', { count: source.pages.filter((p) => p.changed).length })}`}
          </Typography.Text>
        </div>
      ),
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, source) => (
        <Dropdown
          trigger={['click']}
          placement="bottomRight"
          menu={{ items: [{
            key: 'remove', danger: true, label: t('study.sources.remove'),
            onClick: () => run(() => removeSource.mutateAsync({ topicId: id, sourceId: source.id }), 'study.sources.removed'),
          }] }}
        >
          <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('study.sources.moreActions', { name: source.name ?? '' })} />
        </Dropdown>
      ),
    },
  ]

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={topic.name} description={topic.description ?? t('study.today.counts', { due: topic.due, new: topic.new })} />
        <Space wrap>
          <Dropdown
            trigger={['click']}
            menu={{ items: [
              { key: 'edit', label: t('common.edit'), onClick: () => setEditingTopic(true) },
              { key: 'suggest', label: t('study.trails.suggestSub'), onClick: () => setSuggesting(true) },
              {
                key: 'archive', label: t(topic.archivedAt ? 'study.topics.unarchive' : 'study.topics.archive'),
                onClick: () => run(() => setArchived.mutateAsync({ id, archived: !topic.archivedAt }), 'study.topics.saved'),
              },
              { type: 'divider' as const },
              {
                key: 'delete', danger: true, label: t('common.delete'),
                onClick: () => confirm(t('study.topics.deleteConfirm'), topic.name, async () => {
                  if (await run(() => deleteTopic.mutateAsync(id), 'study.topics.deleted')) navigate('/study/topics')
                }),
              },
            ] }}
          >
            <Button icon={<EllipsisOutlined />} aria-label={t('study.topics.moreActions', { name: topic.name })} />
          </Dropdown>
          <Button icon={<PlayCircleOutlined />} disabled={!topic.due && !topic.new} onClick={() => navigate(`/study/review?topicId=${id}`)}>
            {t('study.today.review')}
          </Button>
          <Button icon={<ThunderboltOutlined />} disabled={!pages.length} onClick={() => setGenerating({})}>{t('study.generate.open')}</Button>
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setCardModal({ card: null })}>{t('study.cards.new')}</Button>
        </Space>
      </div>

      {changed.length > 0 && (
        <Alert
          type="warning"
          showIcon
          title={t('study.changed.title', { count: changed.length })}
          description={
            <div className="flex flex-col gap-2">
              <span>{changed.map((p) => p.title || t('study.sources.untitled')).join(', ')}</span>
              <Space wrap>
                <Button size="small" type="primary" onClick={() => setGenerating({ pageIds: changed.map((p) => p.pageId) })}>
                  {t('study.changed.generate')}
                </Button>
                <Button size="small" onClick={() => run(() => markSeen.mutateAsync({ topicId: id, pageIds: changed.map((p) => p.pageId) }), 'study.changed.marked')}>
                  {t('study.changed.markSeen')}
                </Button>
              </Space>
            </div>
          }
        />
      )}

      {drafts > 0 && (
        <Alert
          type="info"
          showIcon
          title={t('study.drafts.waiting', { count: drafts })}
          description={
            <Button size="small" type="primary" onClick={() => navigate(`/study/topics/${id}/drafts`)}>{t('study.drafts.review')}</Button>
          }
        />
      )}

      <Tabs
        items={[
          {
            key: 'cards',
            label: `${t('study.topics.cards')} (${listed.length})`,
            children: (
              <div className="overflow-hidden rounded-xl" style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}>
                <Table
                  rowKey="id"
                  tableLayout="fixed"
                  loading={cards.isLoading}
                  dataSource={listed}
                  columns={cardColumns}
                  pagination={false}
                  onRow={(card) => ({ onClick: () => setCardModal({ card }), className: 'cursor-pointer' })}
                  locale={{ emptyText: t('study.cards.empty') }}
                />
              </div>
            ),
          },
          {
            key: 'sources',
            label: `${t('study.sources.tab')} (${sources.data?.length ?? 0})`,
            children: (
              <div className="flex flex-col gap-3">
                <div className="flex flex-wrap items-center justify-between gap-3">
                  <Typography.Text type="secondary">{t('study.sources.help')}</Typography.Text>
                  <Button icon={<PlusOutlined />} onClick={() => setAddingSource(true)}>{t('study.sources.add')}</Button>
                </div>
                <div className="overflow-hidden rounded-xl" style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}>
                  <Table
                    rowKey="id"
                    tableLayout="fixed"
                    loading={sources.isLoading}
                    dataSource={sources.data}
                    columns={sourceColumns}
                    pagination={false}
                    locale={{ emptyText: t('study.sources.empty') }}
                  />
                </div>
              </div>
            ),
          },
        ]}
      />

      <TopicFormModal open={editingTopic} topic={topic} onClose={() => setEditingTopic(false)} />
      <CardFormModal open={!!cardModal} topicId={id} card={cardModal?.card} pages={pages} onClose={() => setCardModal(null)} />
      {suggesting && <TopicSuggestionsModal
        parent={topic}
        onClose={() => setSuggesting(false)}
        onCreated={(created) => { setSuggesting(false); navigate(`/study/topics/${created.id}`) }}
      />}
      <SourceFormModal open={addingSource} topicId={id} onClose={() => setAddingSource(false)} />
      {generating && (
        <GenerateCardsModal
          topicId={id}
          pages={pages}
          initialPageIds={generating.pageIds}
          onClose={() => setGenerating(null)}
          onDone={() => navigate(`/study/topics/${id}/drafts`)}
        />
      )}
    </div>
  )
}
