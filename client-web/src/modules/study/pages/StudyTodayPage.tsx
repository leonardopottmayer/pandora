import { Link, useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Button, Skeleton, Typography, theme } from 'antd'
import { PlayCircleOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { StatTile } from '@/modules/finances/components/StatTile'
import { useStudyToday, useStudyTopics } from '../hooks/useStudy'

export function StudyTodayPage() {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const navigate = useNavigate()
  const { data, isLoading } = useStudyToday()
  const topics = (useStudyTopics().data ?? []).filter((x) => !x.archivedAt)
  const left = data?.cards.length ?? 0
  const fresh = data?.cards.filter((c) => c.isNew).length ?? 0

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.studyToday')} description={t('study.today.subtitle')} />
        <Button type="primary" icon={<PlayCircleOutlined />} disabled={!left} onClick={() => navigate('/study/review')}>
          {t('study.today.start')}
        </Button>
      </div>

      <div className="flex flex-wrap gap-3">
        <StatTile label={t('study.today.toReview')} value={data ? left - fresh : '—'} note={data?.moreDue ? t('study.today.more', { count: data.moreDue }) : undefined} />
        <StatTile label={t('study.today.new')} value={data ? fresh : '—'} note={data?.moreNew ? t('study.today.more', { count: data.moreNew }) : undefined} />
        <StatTile label={t('study.today.reviewed')} value={data?.reviewedToday ?? '—'} />
        <StatTile label={t('study.today.streak')} value={data ? t('study.today.days', { count: data.streak }) : '—'} />
      </div>

      <SettingsSection title={t('study.today.byTopic')} extra={<Link to="/study/topics">{t('nav.studyTopics')}</Link>}>
        {isLoading ? (
          <div className="p-4"><Skeleton active /></div>
        ) : !topics.length ? (
          <Typography.Paragraph type="secondary" className="!mb-0 p-4">{t('study.today.empty')}</Typography.Paragraph>
        ) : (
          topics.map((topic) => (
            <div
              key={topic.id}
              className="flex items-center justify-between gap-3 border-0 border-b border-solid px-4 py-3 last:border-b-0"
              style={{ borderColor: token.colorBorderSecondary }}
            >
              <div className="flex min-w-0 flex-col">
                <Link to={`/study/topics/${topic.id}`} className="truncate">{topic.name}</Link>
                <Typography.Text type="secondary" className="text-xs">
                  {t('study.today.counts', { due: topic.due, new: topic.new })}
                </Typography.Text>
              </div>
              <Button size="small" disabled={!topic.due && !topic.new} onClick={() => navigate(`/study/review?topicId=${topic.id}`)}>
                {t('study.today.review')}
              </Button>
            </div>
          ))
        )}
      </SettingsSection>
    </div>
  )
}
