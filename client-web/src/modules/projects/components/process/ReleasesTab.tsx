import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, DatePicker, Form, Input, Modal, Select, Table, Tag, Typography } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { PlusOutlined } from '@ant-design/icons'
import dayjs, { type Dayjs } from 'dayjs'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { formatDate } from '@/modules/finances/lib/format'
import { RELEASE_STATES, type ProjectDetailDto, type ReleaseDto, type ReleaseState } from '../../models'
import { useCreateRelease, useDeleteRelease, useReleases, useUpdateRelease } from '../../hooks/usePlanning'
import { RowMenu } from './RowMenu'
import { useProcessActions } from './useProcessActions'

interface ReleaseForm {
  name: string
  targetDate?: Dayjs | null
  state: ReleaseState
  description?: string
}

/** The project's releases: name, target date, state and a description. */
export function ReleasesTab({ detail }: { detail: ProjectDetailDto }) {
  const { t } = useTranslation()
  const { run, confirmDelete } = useProcessActions()
  const key = detail.project.key
  const { data: releases = [], isLoading } = useReleases(key)
  const create = useCreateRelease()
  const update = useUpdateRelease()
  const remove = useDeleteRelease()
  const [editing, setEditing] = useState<ReleaseDto | 'new' | null>(null)
  const [form] = Form.useForm<ReleaseForm>()
  const current = editing && editing !== 'new' ? editing : null

  async function save(v: ReleaseForm) {
    const body = {
      name: v.name.trim(),
      targetDate: v.targetDate?.format('YYYY-MM-DD') ?? null,
      state: v.state,
      description: v.description?.trim() || null,
    }
    const ok = current
      ? await run(() => update.mutateAsync({ key, id: current.id, body }), t('projects.process.saved'))
      : await run(() => create.mutateAsync({ key, body }), t('projects.process.saved'))
    if (ok) setEditing(null)
  }

  const columns: ColumnsType<ReleaseDto> = [
    {
      key: 'name',
      render: (_, r) => (
        <div className="flex min-w-0 flex-col">
          <span className="flex min-w-0 items-center gap-2">
            <span className="truncate">{r.name}</span>
            {r.state !== 'planned' && <Tag className="m-0">{t(`projects.releases.states.${r.state}`)}</Tag>}
          </span>
          {(r.targetDate || r.description) && (
            <Typography.Text type="secondary" className="truncate text-xs tabular-nums">
              {[r.targetDate && formatDate(r.targetDate), r.description].filter(Boolean).join(' · ')}
            </Typography.Text>
          )}
        </div>
      ),
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, r) => (
        <RowMenu
          label={t('projects.process.moreActions', { name: r.name })}
          items={[
            { key: 'edit', label: t('common.edit'), onClick: () => setEditing(r) },
            { type: 'divider' },
            {
              key: 'delete',
              danger: true,
              label: t('common.delete'),
              onClick: () =>
                confirmDelete(t('projects.releases.deleteConfirm'), t('projects.releases.deleteHint', { name: r.name }), () =>
                  remove.mutateAsync({ key, id: r.id }),
                ),
            },
          ]}
        />
      ),
    },
  ]

  return (
    <SettingsSection
      extra={
        <Button type="primary" icon={<PlusOutlined />} onClick={() => setEditing('new')}>
          {t('projects.releases.new')}
        </Button>
      }
    >
      <Table
        rowKey="id"
        tableLayout="fixed"
        showHeader={false}
        pagination={false}
        loading={isLoading}
        dataSource={releases}
        columns={columns}
        locale={{ emptyText: t('projects.releases.empty') }}
        onRow={(r) => ({ onClick: () => setEditing(r), className: 'cursor-pointer' })}
      />
      <Modal
        open={!!editing}
        title={current ? t('projects.releases.edit') : t('projects.releases.new')}
        okText={t('common.save')}
        cancelText={t('common.cancel')}
        confirmLoading={create.isPending || update.isPending}
        onOk={() => form.submit()}
        onCancel={() => setEditing(null)}
        destroyOnHidden
      >
        <Form
          form={form}
          layout="vertical"
          onFinish={save}
          initialValues={{
            name: current?.name ?? '',
            targetDate: current?.targetDate ? dayjs(current.targetDate) : null,
            state: current?.state ?? 'planned',
            description: current?.description ?? '',
          }}
        >
          <Form.Item name="name" label={t('projects.process.name')} rules={[{ required: true, whitespace: true, message: t('projects.process.nameRequired') }]}>
            <Input maxLength={60} autoFocus />
          </Form.Item>
          <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
            <Form.Item name="targetDate" label={t('projects.releases.targetDate')}>
              <DatePicker className="w-full" format="DD/MM/YYYY" />
            </Form.Item>
            <Form.Item name="state" label={t('projects.releases.state')}>
              <Select options={RELEASE_STATES.map((s) => ({ value: s, label: t(`projects.releases.states.${s}`) }))} />
            </Form.Item>
          </div>
          <Form.Item name="description" label={t('projects.releases.description')}>
            <Input.TextArea maxLength={2000} autoSize={{ minRows: 2, maxRows: 6 }} />
          </Form.Item>
        </Form>
      </Modal>
    </SettingsSection>
  )
}
