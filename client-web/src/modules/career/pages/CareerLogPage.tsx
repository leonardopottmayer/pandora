import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router-dom'
import type { Dayjs } from 'dayjs'
import { App, Button, DatePicker, Dropdown, Form, Select, Table, Tag, Typography, theme } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { EllipsisOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { toErrorMessage } from '@/lib/api/envelope'
import { todayIn } from '@/lib/today'
import { formatDate } from '@/modules/finances/lib/format'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { LOG_ENTRY_KINDS, type LogEntryDto, type LogEntryKind } from '../models'
import * as service from '../services/career.service'
import { useConfirmDelete } from '../components/useConfirmDelete'
import { useCareerWrites, useLogEntries, useProjects, useTechnologies } from '../hooks/useCareer'
import { LogEntryFields } from '../components/LogEntryFields'
import { RecordFormModal } from '../components/RecordFormModal'
import { fromApiDate, toApiDate } from '../lib/forms'

interface Values {
  occurredOn: Dayjs
  kind: LogEntryKind
  text: string
  projectId?: string | null
  technologyIds?: string[]
}

const toBody = (v: Values) => ({
  occurredOn: toApiDate(v.occurredOn)!, kind: v.kind, text: v.text.trim(), projectId: v.projectId ?? null, positionId: null, technologyIds: v.technologyIds ?? [],
})

/** The log of the day's work: a quick form on top, the entries below by period, project and kind. */
export function CareerLogPage() {
  const navigate = useNavigate()
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const confirmDelete = useConfirmDelete()
  const { message } = App.useApp()
  const { timeZone } = usePreferences()
  const today = todayIn(timeZone)
  const [form] = Form.useForm<Values>()
  const [range, setRange] = useState<[Dayjs, Dayjs] | null>([today.subtract(3, 'month'), today])
  const [projectId, setProjectId] = useState<string>()
  const [kind, setKind] = useState<LogEntryKind>()
  const [editing, setEditing] = useState<LogEntryDto | null>(null)
  const entries = useLogEntries({ from: toApiDate(range?.[0]) ?? undefined, to: toApiDate(range?.[1]) ?? undefined, projectId, kind })
  const projects = useProjects()
  const technologies = useTechnologies()
  const { save, remove } = useCareerWrites(service.logEntries)
  const projectName = new Map((projects.data ?? []).map((p) => [p.id, p.name]))
  const technologyName = new Map((technologies.data ?? []).map((x) => [x.id, x.name]))
  const defaults = { occurredOn: today, kind: 'delivery' as const, technologyIds: [] }

  async function quickSave(values: Values) {
    try {
      await save.mutateAsync({ body: toBody(values) })
      message.success(t('career.log.created'))
      // Keeps the date and the project: entries often come in a row for the same day and work.
      form.setFieldsValue({ text: '', technologyIds: [] })
    } catch (err) {
      message.error(toErrorMessage(err, t('career.saveError')))
    }
  }


  const columns: ColumnsType<LogEntryDto> = [
    { title: t('career.log.date'), dataIndex: 'occurredOn', width: 110, render: (d: string) => <span className="tabular-nums">{formatDate(d)}</span> },
    {
      title: t('career.log.text'),
      key: 'text',
      render: (_, e) => (
        <div className="flex min-w-0 flex-col">
          <span className="line-clamp-3 whitespace-pre-line">{e.text}</span>
          <Typography.Text type="secondary" className="truncate text-xs">
            {[e.projectId && projectName.get(e.projectId), ...e.technologyIds.map((id) => technologyName.get(id))].filter(Boolean).join(' · ')}
          </Typography.Text>
        </div>
      ),
    },
    { title: t('career.log.kind'), dataIndex: 'kind', width: 120, responsive: ['md'], render: (k: LogEntryKind) => <Tag>{t(`career.logKinds.${k}`)}</Tag> },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, e) => (
        <span onClick={(ev) => ev.stopPropagation()}>
          <Dropdown
            trigger={['click']}
            placement="bottomRight"
            menu={{ items: [
              { key: 'edit', label: t('common.edit'), onClick: () => setEditing(e) },
              { key: 'achievement', label: t('career.achievements.fromLog'), onClick: () => navigate(`/carreira/conquistas?fromLog=${e.id}`) },
              { type: 'divider' as const },
              { key: 'delete', danger: true, label: t('common.delete'), onClick: () => confirmDelete(t('career.log.deleteConfirm'), e.text.slice(0, 120), () => remove.mutateAsync(e.id)) },
            ] }}
          >
            <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('career.log.moreActions', { date: formatDate(e.occurredOn) })} />
          </Dropdown>
        </span>
      ),
    },
  ]

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <PageHeading title={t('nav.careerLog')} description={t('career.log.subtitle')} />

      <div className="rounded-xl px-4 pt-4" style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}>
        <Form form={form} layout="vertical" initialValues={defaults} onFinish={quickSave}>
          <LogEntryFields />
          <Form.Item>
            <Button type="primary" htmlType="submit" loading={save.isPending}>{t('career.log.add')}</Button>
          </Form.Item>
        </Form>
      </div>

      <div className="flex flex-wrap items-center gap-3">
        <DatePicker.RangePicker className="w-full sm:w-auto" format="DD/MM/YYYY" value={range} onChange={(v) => setRange(v as [Dayjs, Dayjs] | null)} />
        <Select
          className="w-full sm:w-56"
          allowClear
          value={projectId}
          onChange={setProjectId}
          placeholder={t('career.log.allProjects')}
          aria-label={t('career.log.allProjects')}
          showSearch={{ optionFilterProp: 'label' }}
          options={(projects.data ?? []).map((p) => ({ value: p.id, label: p.name }))}
        />
        <Select
          className="w-full sm:w-44"
          allowClear
          value={kind}
          onChange={setKind}
          placeholder={t('career.log.allKinds')}
          aria-label={t('career.log.allKinds')}
          options={LOG_ENTRY_KINDS.map((x) => ({ value: x, label: t(`career.logKinds.${x}`) }))}
        />
      </div>

      <SettingsSection>
        <Table
          rowKey="id"
          tableLayout="fixed"
          loading={entries.isLoading}
          dataSource={entries.data ?? []}
          columns={columns}
          pagination={false}
          onRow={(e) => ({ onClick: () => setEditing(e), className: 'cursor-pointer' })}
          locale={{ emptyText: t('career.log.empty') }}
        />
      </SettingsSection>

      <RecordFormModal<Values>
        open={!!editing}
        width={640}
        title={t('career.log.editTitle')}
        initialValues={editing ? { ...editing, occurredOn: fromApiDate(editing.occurredOn) } : {}}
        // Without a project, the entry keeps the position it had (an MCP entry can name a position only).
        onSubmit={(v) => save.mutateAsync({ id: editing!.id, body: { ...toBody(v), positionId: v.projectId ? null : editing!.positionId } })}
        onClose={() => setEditing(null)}
        pending={save.isPending}
        saved={t('career.saved')}
      >
        <LogEntryFields />
      </RecordFormModal>
    </div>
  )
}
