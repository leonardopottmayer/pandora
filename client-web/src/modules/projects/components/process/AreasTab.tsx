import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Form, Input, Modal, Table } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { PlusOutlined } from '@ant-design/icons'
import { SettingsSection } from '@/components/settings/SettingsSection'
import type { AreaDto, ProjectDetailDto } from '../../models'
import { useAreas, useCreateArea, useDeleteArea, useMoveArea, useUpdateArea } from '../../hooks/usePlanning'
import { columnMoves, flattenColumns, type FlatColumn } from '../../lib/boards'
import { RowMenu } from './RowMenu'
import { useProcessActions } from './useProcessActions'

type Editing = { area: AreaDto } | { parentId: string | null }

/** The area tree (Backend › Identity), edited like the iterations. */
export function AreasTab({ detail }: { detail: ProjectDetailDto }) {
  const { t } = useTranslation()
  const { run, confirmDelete } = useProcessActions()
  const key = detail.project.key
  const { data: tree = [], isLoading } = useAreas(key)
  const create = useCreateArea()
  const update = useUpdateArea()
  const move = useMoveArea()
  const remove = useDeleteArea()
  const [editing, setEditing] = useState<Editing | null>(null)
  const [form] = Form.useForm<{ name: string }>()
  const flat = flattenColumns(tree)
  const current = editing && 'area' in editing ? editing.area : null

  async function save({ name }: { name: string }) {
    const ok = current
      ? await run(() => update.mutateAsync({ key, id: current.id, name: name.trim() }), t('projects.process.saved'))
      : await run(() => create.mutateAsync({ key, body: { name: name.trim(), parentId: (editing as { parentId: string | null }).parentId } }), t('projects.process.saved'))
    if (ok) setEditing(null)
  }

  const columns: ColumnsType<FlatColumn<AreaDto>> = [
    {
      key: 'name',
      render: (_, { column: area, depth }) => (
        <span className="block truncate" style={{ paddingLeft: depth * 20 }}>
          {area.name}
        </span>
      ),
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, entry) => {
        const area = entry.column
        const moves = columnMoves(flat, entry)
        const moveTo = (target: { parentId: string | null; position: number } | null) => () => {
          if (target) void run(() => move.mutateAsync({ key, id: area.id, body: target }))
        }
        return (
          <RowMenu
            label={t('projects.process.moreActions', { name: area.name })}
            items={[
              { key: 'edit', label: t('common.edit'), onClick: () => setEditing({ area }) },
              { key: 'child', label: t('projects.areas.addChild'), onClick: () => setEditing({ parentId: area.id }) },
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
                  confirmDelete(t('projects.areas.deleteConfirm'), t('projects.areas.deleteHint', { name: area.path }), () =>
                    remove.mutateAsync({ key, id: area.id }),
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
          {t('projects.areas.new')}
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
        locale={{ emptyText: t('projects.areas.empty') }}
        onRow={(f) => ({ onClick: () => setEditing({ area: f.column }), className: 'cursor-pointer' })}
      />
      <Modal
        open={!!editing}
        title={current ? t('projects.areas.edit') : t('projects.areas.new')}
        okText={t('common.save')}
        cancelText={t('common.cancel')}
        confirmLoading={create.isPending || update.isPending}
        onOk={() => form.submit()}
        onCancel={() => setEditing(null)}
        destroyOnHidden
      >
        <Form form={form} layout="vertical" onFinish={save} initialValues={{ name: current?.name ?? '' }}>
          <Form.Item name="name" label={t('projects.process.name')} rules={[{ required: true, whitespace: true, message: t('projects.process.nameRequired') }]}>
            <Input maxLength={60} autoFocus />
          </Form.Item>
        </Form>
      </Modal>
    </SettingsSection>
  )
}
