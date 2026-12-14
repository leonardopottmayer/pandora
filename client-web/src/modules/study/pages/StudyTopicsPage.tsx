import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Button, Switch, Table, Tag, Typography, theme } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { PlusOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { useStudyTopics } from '../hooks/useStudy'
import { TopicFormModal } from '../components/TopicFormModal'
import type { TopicDto } from '../models'

export function StudyTopicsPage() {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const navigate = useNavigate()
  const [creating, setCreating] = useState(false)
  const [showArchived, setShowArchived] = useState(false)
  const { data, isLoading } = useStudyTopics()
  const topics = (data ?? []).filter((x) => showArchived || !x.archivedAt)

  const columns: ColumnsType<TopicDto> = [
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
    { title: t('study.topics.cards'), dataIndex: 'cards', width: 90, align: 'right', responsive: ['sm'] },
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
        <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>{t('study.topics.new')}</Button>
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
          dataSource={topics}
          columns={columns}
          pagination={false}
          onRow={(topic) => ({ onClick: () => navigate(`/study/topics/${topic.id}`), className: 'cursor-pointer' })}
          locale={{ emptyText: t('study.topics.empty') }}
        />
      </SettingsSection>
      <TopicFormModal open={creating} onClose={() => setCreating(false)} onCreated={(topic) => navigate(`/study/topics/${topic.id}`)} />
    </div>
  )
}
