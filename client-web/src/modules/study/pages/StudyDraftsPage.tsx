import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { App, Button, Dropdown, Result, Skeleton, Space, Table, Typography, theme } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { ArrowLeftOutlined, EllipsisOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { toErrorMessage } from '@/lib/api/envelope'
import { useAcceptDrafts, useDiscardDrafts, useStudyTopics, useTopicCards, useTopicSources } from '../hooks/useStudy'
import { cardAnswer, cardTitle, sourcePages } from '../lib/cards'
import type { CardDto } from '../models'
import { CardFormModal } from '../components/CardFormModal'

/** The drafts the AI proposed for a topic: accept, edit or discard, one by one or the selected ones. */
export function StudyDraftsPage() {
  const { id = '' } = useParams()
  const { t } = useTranslation()
  const { message, modal } = App.useApp()
  const { token } = theme.useToken()
  const navigate = useNavigate()
  const topics = useStudyTopics()
  const topic = topics.data?.find((x) => x.id === id)
  const cards = useTopicCards(id)
  const sources = useTopicSources(id)
  const accept = useAcceptDrafts()
  const discard = useDiscardDrafts()
  const [selected, setSelected] = useState<string[]>([])
  const [editing, setEditing] = useState<CardDto | null>(null)

  if (topics.isLoading) return <Skeleton active />
  if (!topic) return <Result status="404" title={t('study.topics.notFound')} extra={<Link to="/study/topics">{t('nav.studyTopics')}</Link>} />

  const drafts = (cards.data ?? []).filter((c) => c.status === 'draft')
  const pages = sourcePages(sources.data)
  const pageTitle = (pageId: string | null) => pages.find((p) => p.pageId === pageId)?.title
  // Ids still on screen: a selection outlives the rows it named after a refresh.
  const chosen = selected.filter((s) => drafts.some((d) => d.id === s))

  const run = async (action: () => Promise<number>, success: string) => {
    try {
      const count = await action()
      setSelected((s) => s.filter((x) => !chosen.includes(x)))
      message.success(t(success, { count }))
    } catch (err) {
      message.error(toErrorMessage(err, t('study.saveError')))
    }
  }
  const acceptIds = (ids: string[]) => run(async () => (await accept.mutateAsync({ topicId: id, cardIds: ids })).length, 'study.drafts.accepted')
  const discardIds = (ids: string[]) =>
    modal.confirm({
      title: t('study.drafts.discardConfirm', { count: ids.length }),
      okText: t('study.drafts.discard'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: () => run(() => discard.mutateAsync({ topicId: id, cardIds: ids }), 'study.drafts.discarded'),
    })

  const columns: ColumnsType<CardDto> = [
    {
      title: t('study.cards.card'),
      key: 'card',
      render: (_, card) => (
        <div className="flex min-w-0 flex-col gap-0.5">
          <span className="break-words">{cardTitle(card.content)}</span>
          <Typography.Text type="secondary" className="break-words text-sm">{cardAnswer(card.content)}</Typography.Text>
          <Typography.Text type="secondary" className="text-xs">
            {t(`study.kinds.${card.kind}`)}
            {pageTitle(card.sourcePageId) && ` · ${pageTitle(card.sourcePageId)}`}
          </Typography.Text>
        </div>
      ),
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
            menu={{ items: [
              { key: 'accept', label: t('study.drafts.accept'), onClick: () => acceptIds([card.id]) },
              { key: 'edit', label: t('common.edit'), onClick: () => setEditing(card) },
              { type: 'divider' as const },
              { key: 'discard', danger: true, label: t('study.drafts.discard'), onClick: () => discardIds([card.id]) },
            ] }}
          >
            <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('study.cards.moreActions', { name: cardTitle(card.content) })} />
          </Dropdown>
        </span>
      ),
    },
  ]

  const targets = chosen.length ? chosen : drafts.map((d) => d.id)
  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="flex min-w-0 flex-col gap-1">
          <Link to={`/study/topics/${id}`} className="flex items-center gap-1 text-sm"><ArrowLeftOutlined /> {topic.name}</Link>
          <PageHeading title={t('study.drafts.title')} description={t('study.drafts.help')} />
        </div>
        <Space wrap>
          <Button danger disabled={!drafts.length} onClick={() => discardIds(targets)}>
            {chosen.length ? t('study.drafts.discardSelected', { count: chosen.length }) : t('study.drafts.discardAll')}
          </Button>
          <Button type="primary" disabled={!drafts.length} loading={accept.isPending} onClick={() => acceptIds(targets)}>
            {chosen.length ? t('study.drafts.acceptSelected', { count: chosen.length }) : t('study.drafts.acceptAll')}
          </Button>
        </Space>
      </div>

      <div className="overflow-hidden rounded-xl" style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}>
        <Table
          rowKey="id"
          tableLayout="fixed"
          loading={cards.isLoading}
          dataSource={drafts}
          columns={columns}
          pagination={false}
          rowSelection={{ selectedRowKeys: chosen, onChange: (keys) => setSelected(keys as string[]), columnWidth: 40 }}
          onRow={(card) => ({
            // The selection checkbox sits in the row: ticking it must not open the editor.
            onClick: (e) => { if (!(e.target as HTMLElement).closest('.ant-table-selection-column')) setEditing(card) },
            className: 'cursor-pointer',
          })}
          locale={{
            emptyText: (
              <div className="flex flex-col items-center gap-2 py-6">
                <span>{t('study.drafts.empty')}</span>
                <Button onClick={() => navigate(`/study/topics/${id}`)}>{t('study.drafts.backToTopic')}</Button>
              </div>
            ),
          }}
        />
      </div>

      <CardFormModal open={!!editing} topicId={id} card={editing} pages={pages} onClose={() => setEditing(null)} />
    </div>
  )
}
