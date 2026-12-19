import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useSearchParams } from 'react-router-dom'
import { Button, Checkbox, Dropdown, Empty, Select, Spin, Tag, Typography } from 'antd'
import { EllipsisOutlined, PlusOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { ACHIEVEMENT_FORMATS, type AchievementDto, type AchievementFormat } from '../models'
import * as service from '../services/career.service'
import { useConfirmDelete } from '../components/useConfirmDelete'
import { useAchievements, useCareerWrites, useCompanies, usePositions, useProjects, useTechnologies } from '../hooks/useCareer'
import { AchievementFormModal, type AchievementEditing } from '../components/AchievementFormModal'

/**
 * Achievements (spec §8), grouped by position with their project, filtered by technology, format and "without a
 * metric". `?fromLog={id}` opens a new one with that log entry as its source.
 */
export function CareerAchievementsPage() {
  const { t } = useTranslation()
  const confirmDelete = useConfirmDelete()
  const [params, setParams] = useSearchParams()
  const achievements = useAchievements()
  const positions = usePositions()
  const companies = useCompanies()
  const projects = useProjects()
  const technologies = useTechnologies()
  const { remove } = useCareerWrites(service.achievements)
  // Coming from the log ("Turn into achievement"), the form opens with that entry as its source.
  const fromLog = params.get('fromLog')
  const [editing, setEditing] = useState<AchievementEditing | null>(fromLog ? { item: null, fromLogEntryId: fromLog } : null)
  const [technologyId, setTechnologyId] = useState<string>()
  const [format, setFormat] = useState<AchievementFormat>()
  const [withoutMetric, setWithoutMetric] = useState(false)

  useEffect(() => {
    if (fromLog) setParams({}, { replace: true })
  }, [fromLog, setParams])

  const rows = (achievements.data ?? []).filter((a) =>
    (!technologyId || a.technologyIds.includes(technologyId)) && (!format || a.format === format) && (!withoutMetric || !a.metric))

  // Positions newest first; achievements without a position last.
  const order = [...(positions.data ?? [])].sort((a, b) => b.startDate.localeCompare(a.startDate)).map((p) => p.id)
  const groups = new Map<string, AchievementDto[]>()
  for (const a of rows) groups.set(a.positionId ?? '', [...(groups.get(a.positionId ?? '') ?? []), a])
  const keys = [...groups.keys()].sort((a, b) => (a ? order.indexOf(a) : 1e9) - (b ? order.indexOf(b) : 1e9))
  const groupTitle = (id: string) => {
    const p = positions.data?.find((x) => x.id === id)
    return p ? `${p.title} · ${companies.data?.find((c) => c.id === p.companyId)?.name ?? ''}` : t('career.achievements.noPosition')
  }
  const projectName = (id: string | null) => (id ? projects.data?.find((p) => p.id === id)?.name : undefined)

  const row = (a: AchievementDto) => (
    <div key={a.id} role="button" tabIndex={0} onClick={() => setEditing({ item: a })} onKeyDown={(e) => e.key === 'Enter' && setEditing({ item: a })}
      className="flex cursor-pointer items-start gap-3 border-b px-4 py-3 last:border-b-0" style={{ borderColor: 'var(--ant-color-border-secondary)' }}>
      <div className="flex min-w-0 flex-1 flex-col gap-1">
        <div className="flex min-w-0 flex-wrap items-center gap-2">
          <span className="truncate font-medium">{a.title}</span>
          <Tag className="m-0">{t(`career.achievements.formats.${a.format}`)}</Tag>
          {projectName(a.projectId) && <Tag className="m-0" color="blue">{projectName(a.projectId)}</Tag>}
          {!a.metric && <Tag className="m-0" color="warning">{t('career.achievements.noMetric')}</Tag>}
        </div>
        <Typography.Text type="secondary" className="text-sm">{a.text}</Typography.Text>
      </div>
      <span onClick={(e) => e.stopPropagation()}>
        <Dropdown trigger={['click']} placement="bottomRight" menu={{ items: [
          { key: 'edit', label: t('common.edit'), onClick: () => setEditing({ item: a }) },
          { type: 'divider' as const },
          { key: 'delete', danger: true, label: t('common.delete'), onClick: () => confirmDelete(t('career.achievements.deleteConfirm'), a.title, () => remove.mutateAsync(a.id)) },
        ] }}>
          <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('career.moreActions', { name: a.title })} />
        </Dropdown>
      </span>
    </div>
  )

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.careerAchievements')} description={t('career.achievements.subtitle')} />
        <Button type="primary" icon={<PlusOutlined />} onClick={() => setEditing({ item: null })}>{t('career.achievements.new')}</Button>
      </div>
      <div className="flex flex-wrap items-center gap-3">
        <Select className="min-w-48" allowClear showSearch={{ optionFilterProp: 'label' }} placeholder={t('career.achievements.allTechnologies')}
          value={technologyId} onChange={setTechnologyId} aria-label={t('career.technologies.label')}
          options={(technologies.data ?? []).map((x) => ({ value: x.id, label: x.name }))} />
        <Select className="min-w-40" allowClear placeholder={t('career.achievements.allFormats')} value={format} onChange={setFormat}
          aria-label={t('career.achievements.format')}
          options={ACHIEVEMENT_FORMATS.map((f) => ({ value: f, label: t(`career.achievements.formats.${f}`) }))} />
        <Checkbox checked={withoutMetric} onChange={(e) => setWithoutMetric(e.target.checked)}>{t('career.achievements.withoutMetric')}</Checkbox>
      </div>
      {achievements.isLoading ? <Spin /> : keys.length === 0 ? (
        <SettingsSection><Empty className="py-8" description={t('career.achievements.empty')} /></SettingsSection>
      ) : keys.map((k) => <SettingsSection key={k || 'none'} title={groupTitle(k)}>{groups.get(k)!.map(row)}</SettingsSection>)}
      <AchievementFormModal editing={editing} onClose={() => setEditing(null)} />
    </div>
  )
}
