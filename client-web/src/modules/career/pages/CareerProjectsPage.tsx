import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Dropdown, Table, Typography } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { EllipsisOutlined, PlusOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import type { ProjectDto } from '../models'
import * as service from '../services/career.service'
import { useConfirmDelete } from '../components/useConfirmDelete'
import { useCareerWrites, useCompanies, usePositions, useProjects, useTechnologies } from '../hooks/useCareer'
import { ProjectFormModal } from '../components/ProjectFormModal'
import { usePeriodLabel } from '../components/format'

export function CareerProjectsPage() {
  const { t } = useTranslation()
  const confirmDelete = useConfirmDelete()
  const period = usePeriodLabel()
  const projects = useProjects()
  const positions = usePositions()
  const companies = useCompanies()
  const technologies = useTechnologies()
  const { remove } = useCareerWrites(service.projects)
  const [editing, setEditing] = useState<{ item: ProjectDto | null } | null>(null)
  const companyName = new Map((companies.data ?? []).map((c) => [c.id, c.name]))
  const whereOf = (p: ProjectDto) => {
    const position = positions.data?.find((x) => x.id === p.positionId)
    return position ? `${position.title} · ${companyName.get(position.companyId) ?? ''}` : t('career.projects.personal')
  }
  const technologyName = new Map((technologies.data ?? []).map((x) => [x.id, x.name]))
  const rows = [...(projects.data ?? [])].sort((a, b) => (b.startDate ?? '').localeCompare(a.startDate ?? '') || a.name.localeCompare(b.name))


  const columns: ColumnsType<ProjectDto> = [
    {
      title: t('career.projects.project'),
      key: 'name',
      render: (_, p) => (
        <div className="flex min-w-0 flex-col">
          <span className="truncate">{p.name}</span>
          <Typography.Text type="secondary" className="truncate text-xs">
            {[p.role, whereOf(p), period(p.startDate, p.endDate)].filter(Boolean).join(' · ')}
          </Typography.Text>
        </div>
      ),
    },
    {
      title: t('career.technologies.label'),
      key: 'technologies',
      responsive: ['md'],
      render: (_, p) => <Typography.Text type="secondary" className="line-clamp-2 text-sm">{p.technologyIds.map((id) => technologyName.get(id)).join(', ')}</Typography.Text>,
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, p) => (
        <span onClick={(e) => e.stopPropagation()}>
          <Dropdown
            trigger={['click']}
            placement="bottomRight"
            menu={{ items: [
              { key: 'edit', label: t('common.edit'), onClick: () => setEditing({ item: p }) },
              { type: 'divider' as const },
              { key: 'delete', danger: true, label: t('common.delete'), onClick: () => confirmDelete(t('career.projects.deleteConfirm'), p.name, () => remove.mutateAsync(p.id)) },
            ] }}
          >
            <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('career.moreActions', { name: p.name })} />
          </Dropdown>
        </span>
      ),
    },
  ]

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.careerProjects')} description={t('career.projects.subtitle')} />
        <Button type="primary" icon={<PlusOutlined />} onClick={() => setEditing({ item: null })}>{t('career.projects.new')}</Button>
      </div>
      <SettingsSection>
        <Table
          rowKey="id"
          tableLayout="fixed"
          loading={projects.isLoading}
          dataSource={rows}
          columns={columns}
          pagination={false}
          onRow={(p) => ({ onClick: () => setEditing({ item: p }), className: 'cursor-pointer' })}
          locale={{ emptyText: t('career.projects.empty') }}
        />
      </SettingsSection>
      <ProjectFormModal open={!!editing} project={editing?.item ?? null} onClose={() => setEditing(null)} />
    </div>
  )
}
