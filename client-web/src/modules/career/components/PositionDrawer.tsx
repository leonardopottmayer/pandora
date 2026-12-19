import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Drawer, Dropdown, Empty, Space, Tag, Typography, theme } from 'antd'
import { EditOutlined, EllipsisOutlined, ExportOutlined, PlusOutlined } from '@ant-design/icons'
import { usePrivacyToggle } from '@/components/privacy'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { formatDate, formatMoney } from '@/modules/finances/lib/format'
import { todayIn } from '@/lib/today'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import type { ProjectDto, SalaryDto } from '../models'
import * as service from '../services/career.service'
import { useConfirmDelete } from './useConfirmDelete'
import { useCareerWrites, useCompanies, usePositions, useProjects, useSalaries, useTechnologies } from '../hooks/useCareer'
import { formatDuration, salaryHistory, unionMonths } from '../lib/career'
import { usePeriodLabel } from './format'
import { PositionFormModal } from './PositionFormModal'
import { ProjectFormModal } from './ProjectFormModal'
import { SalaryFormModal } from './SalaryFormModal'

/** A position with what belongs to it: its salary history (with each change) and its projects. */
export function PositionDrawer({ positionId, onClose }: { positionId: string | null; onClose: () => void }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const confirmDelete = useConfirmDelete()
  const { timeZone } = usePreferences()
  const privacyToggle = usePrivacyToggle()
  const period = usePeriodLabel()
  const position = usePositions().data?.find((p) => p.id === positionId)
  const company = useCompanies().data?.find((c) => c.id === position?.companyId)
  const technologies = useTechnologies().data ?? []
  const salaries = salaryHistory((useSalaries().data ?? []).filter((s) => s.positionId === positionId)).reverse()
  const projects = (useProjects().data ?? []).filter((p) => p.positionId === positionId)
  const salaryWrites = useCareerWrites(service.salaries)
  const [editingPosition, setEditingPosition] = useState(false)
  const [salary, setSalary] = useState<{ item: SalaryDto | null } | null>(null)
  const [project, setProject] = useState<{ item: ProjectDto | null } | null>(null)


  const months = position ? unionMonths([{ start: position.startDate, end: position.endDate }], todayIn(timeZone).format('YYYY-MM-DD')) : 0

  return (
    <Drawer
      open={!!positionId}
      onClose={onClose}
      size="large"
      title={position ? <span className="flex min-w-0 flex-col"><span className="truncate">{position.title}</span><Typography.Text type="secondary" className="text-xs font-normal">{company?.name}</Typography.Text></span> : null}
      extra={position && <Button icon={<EditOutlined />} onClick={() => setEditingPosition(true)}>{t('common.edit')}</Button>}
    >
      {position && (
        <div className="flex flex-col gap-6">
          <div className="flex flex-col gap-2">
            <Typography.Text type="secondary">
              {[t(`career.employmentTypes.${position.employmentType}`), position.workMode && t(`career.workModes.${position.workMode}`), period(position.startDate, position.endDate), formatDuration(months, t)]
                .filter(Boolean).join(' · ')}
            </Typography.Text>
            {position.summary && <Typography.Paragraph className="!mb-0 whitespace-pre-line">{position.summary}</Typography.Paragraph>}
            {position.technologyIds.length > 0 && (
              <div className="flex flex-wrap gap-1">
                {position.technologyIds.map((id) => <Tag key={id}>{technologies.find((x) => x.id === id)?.name}</Tag>)}
              </div>
            )}
            {position.notesPageId && (
              <Button type="link" className="!px-0 self-start" icon={<ExportOutlined />} href={`/notes/${position.notesPageId}`} target="_blank">
                {t('career.notes.open')}
              </Button>
            )}
          </div>

          <SettingsSection
            title={t('career.salaries.title')}
            extra={<Space>{privacyToggle}<Button size="small" icon={<PlusOutlined />} onClick={() => setSalary({ item: null })}>{t('career.salaries.new')}</Button></Space>}
          >
            {salaries.length === 0 ? (
              <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={t('career.salaries.empty')} />
            ) : (
              salaries.map((s) => (
                <div key={s.id} className="flex items-center gap-3 border-0 border-b border-solid px-4 py-2 last:border-b-0" style={{ borderColor: token.colorBorderSecondary }}>
                  <div className="flex min-w-0 flex-1 flex-col">
                    <span className="tabular-nums">
                      {formatMoney(s.amount, s.currency)}{' '}
                      <Typography.Text type="secondary" className="text-xs">{t(`career.salaryPeriods.${s.period}`)}</Typography.Text>
                    </span>
                    <Typography.Text type="secondary" className="truncate text-xs">
                      {[t('career.salaries.since', { date: formatDate(s.effectiveFrom) }), s.benefits].filter(Boolean).join(' · ')}
                    </Typography.Text>
                  </div>
                  {s.change !== null && (
                    <span className="text-sm tabular-nums" style={{ color: s.change > 0 ? token.colorSuccess : s.change < 0 ? token.colorError : token.colorTextSecondary }}>
                      {`${s.change > 0 ? '+' : ''}${s.change.toFixed(1)}%`}
                    </span>
                  )}
                  <Dropdown
                    trigger={['click']}
                    placement="bottomRight"
                    menu={{ items: [
                      { key: 'edit', label: t('common.edit'), onClick: () => setSalary({ item: s }) },
                      { type: 'divider' as const },
                      { key: 'delete', danger: true, label: t('common.delete'), onClick: () => confirmDelete(t('career.salaries.deleteConfirm'), formatDate(s.effectiveFrom), () => salaryWrites.remove.mutateAsync(s.id)) },
                    ] }}
                  >
                    <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('career.salaries.moreActions', { date: formatDate(s.effectiveFrom) })} />
                  </Dropdown>
                </div>
              ))
            )}
          </SettingsSection>

          <SettingsSection
            title={t('career.projects.title')}
            extra={<Button size="small" icon={<PlusOutlined />} onClick={() => setProject({ item: null })}>{t('career.projects.new')}</Button>}
          >
            {projects.length === 0 ? (
              <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={t('career.projects.emptyPosition')} />
            ) : (
              projects.map((p) => (
                <button
                  key={p.id}
                  type="button"
                  className="flex w-full cursor-pointer flex-col border-0 border-b border-solid bg-transparent px-4 py-2 text-left last:border-b-0"
                  style={{ borderColor: token.colorBorderSecondary, color: token.colorText }}
                  onClick={() => setProject({ item: p })}
                >
                  <span className="truncate">{p.name}</span>
                  <Typography.Text type="secondary" className="truncate text-xs">
                    {[p.role, period(p.startDate, p.endDate)].filter(Boolean).join(' · ')}
                  </Typography.Text>
                </button>
              ))
            )}
          </SettingsSection>
        </div>
      )}

      <PositionFormModal open={editingPosition} position={position ?? null} onClose={() => setEditingPosition(false)} />
      {positionId && (
        <SalaryFormModal open={!!salary} positionId={positionId} salary={salary?.item ?? null} last={salaries[0]} onClose={() => setSalary(null)} />
      )}
      <ProjectFormModal open={!!project} project={project?.item ?? null} positionId={positionId ?? undefined} onClose={() => setProject(null)} />
    </Drawer>
  )
}
