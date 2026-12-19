import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Dropdown, Table, Typography } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { EllipsisOutlined, PlusOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import type { TechnologyDto } from '../models'
import * as service from '../services/career.service'
import { useConfirmDelete } from '../components/useConfirmDelete'
import { useCareerWrites, useTechnologies } from '../hooks/useCareer'
import { formatDuration } from '../lib/career'
import { TechnologyFormModal } from '../components/TechnologyFormModal'

/** Every technology with its time (the union of the positions and projects that used it) and where it was used. */
export function CareerTechnologiesPage() {
  const { t } = useTranslation()
  const confirmDelete = useConfirmDelete()
  const technologies = useTechnologies()
  const { remove } = useCareerWrites(service.technologies)
  const [editing, setEditing] = useState<{ item: TechnologyDto | null } | null>(null)


  const usage = (x: TechnologyDto) =>
    [
      x.positionIds.length && t('career.technologies.positions', { count: x.positionIds.length }),
      x.projectIds.length && t('career.technologies.projects', { count: x.projectIds.length }),
      x.logEntries && t('career.technologies.logEntries', { count: x.logEntries }),
    ].filter(Boolean).join(' · ') || t('career.technologies.unused')

  const columns: ColumnsType<TechnologyDto> = [
    {
      title: t('career.technologies.name'),
      dataIndex: 'name',
      sorter: (a, b) => a.name.localeCompare(b.name),
      render: (_, x) => (
        <div className="flex min-w-0 flex-col">
          <span className="truncate">{x.name}</span>
          <Typography.Text type="secondary" className="truncate text-xs">{t(`career.technologyCategories.${x.category}`)} · {usage(x)}</Typography.Text>
        </div>
      ),
    },
    {
      title: t('career.technologies.time'),
      dataIndex: 'months',
      width: 170,
      align: 'right',
      defaultSortOrder: 'descend',
      sorter: (a, b) => a.months - b.months,
      render: (m: number) => <span className="tabular-nums">{m ? formatDuration(m, t) : '—'}</span>,
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, x) => (
        <span onClick={(e) => e.stopPropagation()}>
          <Dropdown
            trigger={['click']}
            placement="bottomRight"
            menu={{ items: [
              { key: 'edit', label: t('common.edit'), onClick: () => setEditing({ item: x }) },
              { type: 'divider' as const },
              { key: 'delete', danger: true, label: t('common.delete'), onClick: () => confirmDelete(t('career.technologies.deleteConfirm'), x.name, () => remove.mutateAsync(x.id)) },
            ] }}
          >
            <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('career.moreActions', { name: x.name })} />
          </Dropdown>
        </span>
      ),
    },
  ]

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.careerTechnologies')} description={t('career.technologies.subtitle')} />
        <Button type="primary" icon={<PlusOutlined />} onClick={() => setEditing({ item: null })}>{t('career.technologies.new')}</Button>
      </div>
      <SettingsSection>
        <Table
          rowKey="id"
          tableLayout="fixed"
          loading={technologies.isLoading}
          dataSource={technologies.data ?? []}
          columns={columns}
          pagination={false}
          onRow={(x) => ({ onClick: () => setEditing({ item: x }), className: 'cursor-pointer' })}
          locale={{ emptyText: t('career.technologies.empty') }}
        />
      </SettingsSection>
      <TechnologyFormModal open={!!editing} technology={editing?.item ?? null} onClose={() => setEditing(null)} />
    </div>
  )
}
