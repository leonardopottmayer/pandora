import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, DatePicker, Form, Input, Modal, Table, Tag, Typography } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { PlusOutlined } from '@ant-design/icons'
import dayjs, { type Dayjs } from 'dayjs'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { formatDate } from '@/modules/finances/lib/format'
import type { IterationDto, ProjectDetailDto } from '../../models'
import { useCreateIteration, useDeleteIteration, useIterations, useMoveIteration, useUpdateIteration } from '../../hooks/usePlanning'
import { columnMoves, type FlatColumn } from '../../lib/boards'
import { flattenIterations } from '../../lib/planning'
import { RowMenu } from './RowMenu'
import { useProcessActions } from './useProcessActions'

interface IterationForm {
  name: string
  dates?: [Dayjs, Dayjs] | null
  goal?: string
}

type Editing = { iteration: IterationDto } | { parentId: string | null }

/** The iteration tree (2026 › Q4 › Sprint 23): an iteration with dates is a sprint. */
export function IterationsTab({ detail }: { detail: ProjectDetailDto }) {
  const { t } = useTranslation()
  const { run, confirmDelete } = useProcessActions()
  const key = detail.project.key
  const { data: tree = [], isLoading } = useIterations(key)
  const create = useCreateIteration()
  const update = useUpdateIteration()
  const move = useMoveIteration()
  const remove = useDeleteIteration()
  const [editing, setEditing] = useState<Editing | null>(null)
  const [form] = Form.useForm<IterationForm>()
  const flat = flattenIterations(tree)
  const current = editing && 'iteration' in editing ? editing.iteration : null

  async function save(v: IterationForm) {
    const body = {
      name: v.name.trim(),
      startDate: v.dates?.[0].format('YYYY-MM-DD') ?? null,
      endDate: v.dates?.[1].format('YYYY-MM-DD') ?? null,
      goal: v.goal?.trim() || null,
    }
    const ok = current
      ? await run(() => update.mutateAsync({ key, id: current.id, body: { ...body, daysOff: current.daysOff } }), t('projects.process.saved'))
      : await run(() => create.mutateAsync({ key, body: { ...body, parentId: (editing as { parentId: string | null }).parentId } }), t('projects.process.saved'))
    if (ok) setEditing(null)
  }

  const columns: ColumnsType<FlatColumn<IterationDto>> = [
    {
      key: 'name',
      render: (_, { column: it, depth }) => (
        <div className="flex min-w-0 flex-col" style={{ paddingLeft: depth * 20 }}>
          <span className="flex min-w-0 items-center gap-2">
            <span className="truncate">{it.name}</span>
            {it.state !== 'planned' && <Tag className="m-0">{t(`projects.iterations.states.${it.state}`)}</Tag>}
          </span>
          {it.isSprint && (
            <Typography.Text type="secondary" className="text-xs tabular-nums">
              {formatDate(it.startDate)} – {formatDate(it.endDate)}
            </Typography.Text>
          )}
        </div>
      ),
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, entry) => {
        const it = entry.column
        const moves = columnMoves(flat, entry)
        const moveTo = (target: { parentId: string | null; position: number } | null) => () => {
          if (target) void run(() => move.mutateAsync({ key, id: it.id, body: target }))
        }
        return (
          <RowMenu
            label={t('projects.process.moreActions', { name: it.name })}
            items={[
              { key: 'edit', label: t('common.edit'), onClick: () => setEditing({ iteration: it }) },
              { key: 'child', label: t('projects.iterations.addChild'), onClick: () => setEditing({ parentId: it.id }) },
              { key: 'up', label: t('projects.process.moveUp'), disabled: !moves.up, onClick: moveTo(moves.up) },
              { key: 'down', label: t('projects.process.moveDown'), disabled: !moves.down, onClick: moveTo(moves.down) },
              { key: 'indent', label: t('projects.iterations.indent'), disabled: !moves.indent, onClick: moveTo(moves.indent) },
              { key: 'outdent', label: t('projects.iterations.outdent'), disabled: !moves.outdent, onClick: moveTo(moves.outdent) },
              { type: 'divider' },
              {
                key: 'delete',
                danger: true,
                label: t('common.delete'),
                onClick: () =>
                  confirmDelete(t('projects.iterations.deleteConfirm'), t('projects.iterations.deleteHint', { name: it.path }), () =>
                    remove.mutateAsync({ key, id: it.id }),
                  ),
              },
            ]}
          />
        )
      },
    },
  ]

  return (
    <SettingsSection
      extra={
        <Button type="primary" icon={<PlusOutlined />} onClick={() => setEditing({ parentId: null })}>
          {t('projects.iterations.new')}
        </Button>
      }
    >
      <Table
        rowKey={(f) => f.column.id}
        tableLayout="fixed"
        showHeader={false}
        pagination={false}
        loading={isLoading}
        dataSource={flat}
        columns={columns}
        locale={{ emptyText: t('projects.iterations.empty') }}
        onRow={(f) => ({ onClick: () => setEditing({ iteration: f.column }), className: 'cursor-pointer' })}
      />
      <Modal
        open={!!editing}
        title={current ? t('projects.iterations.edit') : t('projects.iterations.new')}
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
            dates: current?.startDate && current.endDate ? [dayjs(current.startDate), dayjs(current.endDate)] : null,
            goal: current?.goal ?? '',
          }}
        >
          <Form.Item name="name" label={t('projects.process.name')} rules={[{ required: true, whitespace: true, message: t('projects.process.nameRequired') }]}>
            <Input maxLength={60} autoFocus />
          </Form.Item>
          <Form.Item name="dates" label={t('projects.iterations.dates')} extra={t('projects.iterations.datesHint')}>
            <DatePicker.RangePicker className="w-full" format="DD/MM/YYYY" />
          </Form.Item>
          <Form.Item name="goal" label={t('projects.iterations.goal')}>
            <Input.TextArea maxLength={500} autoSize={{ minRows: 2, maxRows: 5 }} />
          </Form.Item>
        </Form>
      </Modal>
    </SettingsSection>
  )
}
