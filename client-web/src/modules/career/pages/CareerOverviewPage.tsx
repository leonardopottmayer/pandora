import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'
import { Button, Empty, Progress, Spin, Timeline, Typography, theme } from 'antd'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { todayIn } from '@/lib/today'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { StatTile } from '@/modules/finances/components/StatTile'
import { useCompanies, usePositions, useTechnologies } from '../hooks/useCareer'
import { byRecency, currentPositions, formatDuration, unionMonths } from '../lib/career'
import { usePeriodLabel } from '../components/format'

const TOP_TECHNOLOGIES = 10

/** The career at a glance: where the user is now, how long they've worked, the timeline and the technologies with most time. */
export function CareerOverviewPage() {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { timeZone } = usePreferences()
  const today = todayIn(timeZone).format('YYYY-MM-DD')
  const period = usePeriodLabel()
  const companies = useCompanies()
  const positions = usePositions()
  const technologies = useTechnologies()
  const companyName = new Map((companies.data ?? []).map((c) => [c.id, c.name]))
  const all = [...(positions.data ?? [])].sort(byRecency)
  const current = currentPositions(all)
  const experience = unionMonths(all.map((p) => ({ start: p.startDate, end: p.endDate })), today)
  const top = [...(technologies.data ?? [])].filter((x) => x.months > 0).sort((a, b) => b.months - a.months).slice(0, TOP_TECHNOLOGIES)
  const loading = companies.isLoading || positions.isLoading

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <PageHeading title={t('nav.careerOverview')} description={t('career.overview.subtitle')} />

      <div className="flex flex-wrap gap-3">
        <StatTile
          label={t('career.overview.current')}
          value={current[0]?.title ?? '—'}
          note={current.length ? current.map((p) => companyName.get(p.companyId)).join(' · ') : undefined}
        />
        <StatTile label={t('career.overview.experience')} value={all.length ? formatDuration(experience, t) : '—'} />
        <StatTile label={t('career.overview.topTechnology')} value={top[0]?.name ?? '—'} note={top[0] ? formatDuration(top[0].months, t) : undefined} />
      </div>

      {loading ? (
        <div className="flex justify-center p-8"><Spin /></div>
      ) : all.length === 0 ? (
        <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={t('career.overview.empty')}>
          <Link to="/carreira/empresas"><Button type="primary">{t('career.overview.start')}</Button></Link>
        </Empty>
      ) : (
        <div className="grid grid-cols-1 gap-6 lg:grid-cols-2">
          <SettingsSection title={t('career.overview.timeline')}>
            <div className="px-4 pt-4">
              <Timeline
                items={all.map((p) => ({
                  color: p.endDate ? 'gray' : token.colorPrimary,
                  content: (
                    <div className="flex min-w-0 flex-col">
                      <span className="truncate">{p.title} · {companyName.get(p.companyId)}</span>
                      <Typography.Text type="secondary" className="text-xs">
                        {period(p.startDate, p.endDate)} · {formatDuration(unionMonths([{ start: p.startDate, end: p.endDate }], today), t)}
                      </Typography.Text>
                    </div>
                  ),
                }))}
              />
            </div>
          </SettingsSection>
          <SettingsSection title={t('career.overview.technologies')} extra={<Link to="/carreira/tecnologias">{t('career.overview.allTechnologies')}</Link>}>
            {top.length === 0 ? (
              <Empty className="py-6" image={Empty.PRESENTED_IMAGE_SIMPLE} description={t('career.overview.noTechnologyTime')} />
            ) : (
              <div className="flex flex-col gap-2 px-4 py-3">
                {top.map((x) => (
                  <div key={x.id} className="flex items-center gap-3">
                    <span className="w-32 shrink-0 truncate">{x.name}</span>
                    <Progress className="!m-0 min-w-0 flex-1" percent={(x.months / top[0].months) * 100} showInfo={false} size="small" />
                    <Typography.Text type="secondary" className="w-28 shrink-0 text-right text-xs tabular-nums">{formatDuration(x.months, t)}</Typography.Text>
                  </div>
                ))}
              </div>
            )}
          </SettingsSection>
        </div>
      )}
    </div>
  )
}
