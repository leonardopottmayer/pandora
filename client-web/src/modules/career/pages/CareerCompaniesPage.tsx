import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Dropdown, Empty, Space, Spin, Typography, theme } from 'antd'
import { EllipsisOutlined, PlusOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { todayIn } from '@/lib/today'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import type { CompanyDto, PositionDto } from '../models'
import * as service from '../services/career.service'
import { useConfirmDelete } from '../components/useConfirmDelete'
import { useCareerWrites, useCompanies, usePositions } from '../hooks/useCareer'
import { byRecency, formatDuration, unionMonths } from '../lib/career'
import { CompanyFormModal } from '../components/CompanyFormModal'
import { PositionDrawer } from '../components/PositionDrawer'
import { PositionFormModal } from '../components/PositionFormModal'
import { usePeriodLabel } from '../components/format'

/** Companies, each with its positions; a position opens with its salaries and projects. */
export function CareerCompaniesPage() {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const confirmDelete = useConfirmDelete()
  const { timeZone } = usePreferences()
  const today = todayIn(timeZone).format('YYYY-MM-DD')
  const period = usePeriodLabel()
  const companies = useCompanies()
  const positions = usePositions()
  const companyWrites = useCareerWrites(service.companies)
  const positionWrites = useCareerWrites(service.positions)
  const [company, setCompany] = useState<{ item: CompanyDto | null } | null>(null)
  const [newPosition, setNewPosition] = useState<{ companyId?: string } | null>(null)
  const [openPositionId, setOpenPositionId] = useState<string | null>(null)

  const all = [...(positions.data ?? [])].sort(byRecency)
  // Companies by their latest position; those without positions last, by name.
  const groups = (companies.data ?? [])
    .map((c) => ({ company: c, positions: all.filter((p) => p.companyId === c.id) }))
    .sort((a, b) => (a.positions.length && b.positions.length ? byRecency(a.positions[0], b.positions[0]) : b.positions.length - a.positions.length || a.company.name.localeCompare(b.company.name)))


  const positionRow = (p: PositionDto) => (
    <div
      key={p.id}
      role="button"
      tabIndex={0}
      onClick={() => setOpenPositionId(p.id)}
      onKeyDown={(e) => e.key === 'Enter' && setOpenPositionId(p.id)}
      className="flex cursor-pointer items-center gap-3 border-0 border-b border-solid px-4 py-2.5 last:border-b-0"
      style={{ borderColor: token.colorBorderSecondary }}
    >
      <div className="flex min-w-0 flex-1 flex-col">
        <span className="truncate">{p.title}</span>
        <Typography.Text type="secondary" className="truncate text-xs">
          {[t(`career.employmentTypes.${p.employmentType}`), p.workMode && t(`career.workModes.${p.workMode}`), period(p.startDate, p.endDate)].filter(Boolean).join(' · ')}
        </Typography.Text>
      </div>
      <Typography.Text type="secondary" className="hidden text-sm tabular-nums sm:inline">
        {formatDuration(unionMonths([{ start: p.startDate, end: p.endDate }], today), t)}
      </Typography.Text>
      <span onClick={(e) => e.stopPropagation()}>
        <Dropdown
          trigger={['click']}
          placement="bottomRight"
          menu={{ items: [
            { key: 'open', label: t('career.positions.open'), onClick: () => setOpenPositionId(p.id) },
            { type: 'divider' as const },
            { key: 'delete', danger: true, label: t('common.delete'), onClick: () => confirmDelete(t('career.positions.deleteConfirm'), p.title, () => positionWrites.remove.mutateAsync(p.id)) },
          ] }}
        >
          <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('career.moreActions', { name: p.title })} />
        </Dropdown>
      </span>
    </div>
  )

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.careerCompanies')} description={t('career.companies.subtitle')} />
        <Space wrap>
          <Button icon={<PlusOutlined />} disabled={!companies.data?.length} onClick={() => setNewPosition({})}>{t('career.positions.new')}</Button>
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setCompany({ item: null })}>{t('career.companies.new')}</Button>
        </Space>
      </div>

      <div className="overflow-hidden rounded-xl" style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}>
        {companies.isLoading || positions.isLoading ? (
          <div className="flex justify-center p-8"><Spin /></div>
        ) : groups.length === 0 ? (
          <Empty className="py-8" image={Empty.PRESENTED_IMAGE_SIMPLE} description={t('career.companies.empty')} />
        ) : (
          groups.map(({ company: c, positions: list }) => (
            <section key={c.id}>
              <div
                className="sticky top-0 z-10 flex items-center gap-2 border-x-0 border-b border-t border-solid px-4 py-1.5 first:border-t-0"
                style={{ borderColor: token.colorBorderSecondary, background: token.colorBgContainer, boxShadow: `inset 0 0 0 9999px ${token.colorFillAlter}` }}
              >
                <span className="min-w-0 flex-1 truncate text-xs font-semibold uppercase tracking-wider" style={{ color: token.colorTextSecondary }}>
                  {c.name}
                  {c.location && <span className="font-normal normal-case tracking-normal"> · {c.location}</span>}
                </span>
                <Dropdown
                  trigger={['click']}
                  placement="bottomRight"
                  menu={{ items: [
                    { key: 'position', label: t('career.positions.new'), onClick: () => setNewPosition({ companyId: c.id }) },
                    { key: 'edit', label: t('common.edit'), onClick: () => setCompany({ item: c }) },
                    { type: 'divider' as const },
                    { key: 'delete', danger: true, label: t('common.delete'), onClick: () => confirmDelete(t('career.companies.deleteConfirm'), c.name, () => companyWrites.remove.mutateAsync(c.id)) },
                  ] }}
                >
                  <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('career.moreActions', { name: c.name })} />
                </Dropdown>
              </div>
              {list.length ? list.map(positionRow) : (
                <Typography.Text type="secondary" className="block px-4 py-2.5 text-sm">{t('career.companies.noPositions')}</Typography.Text>
              )}
            </section>
          ))
        )}
      </div>

      <CompanyFormModal open={!!company} company={company?.item ?? null} onClose={() => setCompany(null)} />
      <PositionFormModal open={!!newPosition} position={null} companyId={newPosition?.companyId} onClose={() => setNewPosition(null)} />
      <PositionDrawer positionId={openPositionId} onClose={() => setOpenPositionId(null)} />
    </div>
  )
}
