import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Dropdown, Table, Tag, Typography } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { EllipsisOutlined, PlusOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { CREDENTIAL_KINDS, type CredentialDto } from '../models'
import * as service from '../services/career.service'
import { useConfirmDelete } from '../components/useConfirmDelete'
import { useCareerWrites, useCredentials } from '../hooks/useCareer'
import { CredentialFormModal } from '../components/CredentialFormModal'
import { usePeriodLabel } from '../components/format'

/** Education, certifications, courses, languages and awards, by kind and newest first. */
export function CareerCredentialsPage() {
  const { t } = useTranslation()
  const confirmDelete = useConfirmDelete()
  const period = usePeriodLabel()
  const credentials = useCredentials()
  const { remove } = useCareerWrites(service.credentials)
  const [editing, setEditing] = useState<{ item: CredentialDto | null } | null>(null)
  const rows = [...(credentials.data ?? [])].sort((a, b) =>
    CREDENTIAL_KINDS.indexOf(a.kind) - CREDENTIAL_KINDS.indexOf(b.kind) || (b.endDate ?? b.startDate ?? '').localeCompare(a.endDate ?? a.startDate ?? ''))

  const columns: ColumnsType<CredentialDto> = [
    {
      title: t('career.credentials.title'),
      key: 'title',
      render: (_, c) => (
        <div className="flex min-w-0 flex-col">
          <span className="truncate">{c.title}</span>
          <Typography.Text type="secondary" className="truncate text-xs">
            <span className="md:hidden">{t(`career.credentialKinds.${c.kind}`)} · </span>
            {[c.institution, c.level, period(c.startDate, c.endDate)].filter(Boolean).join(' · ')}
          </Typography.Text>
        </div>
      ),
    },
    { title: t('career.credentials.kind'), dataIndex: 'kind', width: 140, responsive: ['md'], render: (k: CredentialDto['kind']) => <Tag>{t(`career.credentialKinds.${k}`)}</Tag> },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, c) => (
        <span onClick={(e) => e.stopPropagation()}>
          <Dropdown
            trigger={['click']}
            placement="bottomRight"
            menu={{ items: [
              { key: 'edit', label: t('common.edit'), onClick: () => setEditing({ item: c }) },
              { type: 'divider' as const },
              { key: 'delete', danger: true, label: t('common.delete'), onClick: () => confirmDelete(t('career.credentials.deleteConfirm'), c.title, () => remove.mutateAsync(c.id)) },
            ] }}
          >
            <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('career.moreActions', { name: c.title })} />
          </Dropdown>
        </span>
      ),
    },
  ]

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.careerCredentials')} description={t('career.credentials.subtitle')} />
        <Button type="primary" icon={<PlusOutlined />} onClick={() => setEditing({ item: null })}>{t('career.credentials.new')}</Button>
      </div>
      <SettingsSection>
        <Table
          rowKey="id"
          tableLayout="fixed"
          loading={credentials.isLoading}
          dataSource={rows}
          columns={columns}
          pagination={false}
          onRow={(c) => ({ onClick: () => setEditing({ item: c }), className: 'cursor-pointer' })}
          locale={{ emptyText: t('career.credentials.empty') }}
        />
      </SettingsSection>
      <CredentialFormModal open={!!editing} credential={editing?.item ?? null} onClose={() => setEditing(null)} />
    </div>
  )
}
