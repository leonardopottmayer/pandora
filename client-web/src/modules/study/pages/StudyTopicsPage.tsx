import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Button, Progress, Space, Switch, Table, Tag, Tooltip, Typography, theme } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { BulbOutlined, PlusOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { useStudyTopics } from '../hooks/useStudy'
import { TopicFormModal } from '../components/TopicFormModal'
import { TopicSuggestionsModal } from '../components/TopicSuggestionsModal'
import { topicTree, type TopicRow } from '../lib/topicTree'

export function StudyTopicsPage() {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const navigate = useNavigate()
  const [creating, setCreating] = useState(false)
  const [suggesting, setSuggesting] = useState(false)
  const [showArchived, setShowArchived] = useState(false)
  // Every branch starts open, so the whole tree (and its gaps) shows; the user closes what they want.
  const [collapsed, setCollapsed] = useState<Set<string>>(new Set())
  const { data, isLoading } = useStudyTopics()
  const tree = topicTree((data ?? []).filter((x) => showArchived || !x.archivedAt))
  const branches = (data ?? []).filter((x) => x.parentId).map((x) => x.parentId!)
  const expanded = [...new Set(branches)].filter((id) => !collapsed.has(id))

  const columns: ColumnsType<TopicRow> = [
    {
      title: t('study.topics.topic'),
      dataIndex: 'name',
      render: (name: string, topic) => (
        <div className="flex min-w-0 flex-col">
          <span className="flex flex-wrap items-center gap-2">
            <Link to={`/study/topics/${topic.id}`} style={topic.archivedAt ? { color: token.colorTextTertiary } : undefined}>{name}</Link>
            {topic.archivedAt && <Tag>{t('study.topics.archivedStatus')}</Tag>}
          </span>
          {topic.description && <Typography.Text type="secondary" className="truncate text-xs">{topic.description}</Typography.Text>}
        </div>
      ),
    },
    {
      title: t('study.trails.mastery'),
      key: 'mastery',
      width: 150,
      responsive: ['sm'],
      render: (_, topic) => topic.cards === 0
        ? <Tag color="gold">{t('study.trails.toStudy')}</Tag>
        : (
          <Tooltip title={t('study.trails.masteryHelp', { mastered: topic.mastered, cards: topic.cards })}>
            <Progress percent={Math.round((topic.mastered / topic.cards) * 100)} size="small" />
          </Tooltip>
        ),
    },
    { title: t('study.topics.cards'), dataIndex: 'cards', width: 90, align: 'right', responsive: ['md'] },
    {
      title: t('study.topics.today'),
      key: 'today',
      width: 140,
      align: 'right',
      render: (_, topic) => (
        <span className="tabular-nums">{t('study.today.counts', { due: topic.due, new: topic.new })}</span>
      ),
    },
  ]

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.studyTopics')} description={t('study.topics.subtitle')} />
        <Space wrap>
          <Button icon={<BulbOutlined />} onClick={() => setSuggesting(true)}>{t('study.trails.suggest')}</Button>
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>{t('study.topics.new')}</Button>
        </Space>
      </div>
      <SettingsSection
        extra={
          <label className="flex cursor-pointer items-center gap-2 text-sm" style={{ color: token.colorTextSecondary }}>
            <Switch size="small" checked={showArchived} onChange={setShowArchived} />
            {t('study.topics.showArchived')}
          </label>
        }
      >
        <Table
          rowKey="id"
          tableLayout="fixed"
          loading={isLoading}
          dataSource={tree}
          columns={columns}
          pagination={false}
          expandable={{
            expandedRowKeys: expanded,
            onExpand: (open, topic) => setCollapsed((prev) => {
              const next = new Set(prev)
              if (open) next.delete(topic.id)
              else next.add(topic.id)
              return next
            }),
          }}
          onRow={(topic) => ({ onClick: () => navigate(`/study/topics/${topic.id}`), className: 'cursor-pointer' })}
          locale={{ emptyText: t('study.topics.empty') }}
        />
      </SettingsSection>
      {suggesting && (
        <TopicSuggestionsModal parent={null} onClose={() => setSuggesting(false)} onCreated={(topic) => navigate(`/study/topics/${topic.id}`)} />
      )}
      <TopicFormModal open={creating} onClose={() => setCreating(false)} onCreated={(topic) => navigate(`/study/topics/${topic.id}`)} />
    </div>
  )
}
