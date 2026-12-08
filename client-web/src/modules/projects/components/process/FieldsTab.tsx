import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, ColorPicker, Form, Input, InputNumber, Modal, Select, Table, Typography } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import type { Color } from 'antd/es/color-picker'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { FIELD_TYPES, type CustomFieldDto, type FieldConfig, type FieldType, type ProjectDetailDto } from '../../models'
import { useCreateField, useDeleteField, useOrderFields, useUpdateField } from '../../hooks/useProjects'
import { moveId } from '../../lib/process'
import { RowMenu } from './RowMenu'
import { useProcessActions } from './useProcessActions'

/** The project's custom fields; a type picks which of them its form shows. */
export function FieldsTab({ detail }: { detail: ProjectDetailDto }) {
  const { t } = useTranslation()
  const { run, confirmDelete, moveItems } = useProcessActions()
  const [editing, setEditing] = useState<CustomFieldDto | 'new' | null>(null)
  const order = useOrderFields()
  const remove = useDeleteField()
  const key = detail.project.key
  const fields = [...detail.fields].sort((a, b) => a.position - b.position)
  const usedBy = (id: string) => detail.types.filter((x) => x.fields.some((f) => f.fieldId === id)).map((x) => x.name)

  const columns: ColumnsType<CustomFieldDto> = [
    {
      key: 'name',
      render: (_, field) => (
        <div className="flex min-w-0 flex-col">
          <span className="truncate">{field.name}</span>
          <Typography.Text type="secondary" className="truncate text-xs">
            {[t(`projects.fieldTypes.${field.type}`), usedBy(field.id).join(', ')].filter(Boolean).join(' · ')}
          </Typography.Text>
        </div>
      ),
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, field, index) => (
        <RowMenu
          label={t('projects.process.moreActions', { name: field.name })}
          items={[
            { key: 'edit', label: t('common.edit'), onClick: () => setEditing(field) },
            ...moveItems(index, fields.length, (delta) =>
              run(() => order.mutateAsync({ key, ids: moveId(fields.map((f) => f.id), index, delta) })),
            ),
            { type: 'divider' },
            {
              key: 'delete',
              danger: true,
              label: t('common.delete'),
              onClick: () =>
                confirmDelete(t('projects.customFields.deleteConfirm'), t('projects.customFields.deleteHint', { name: field.name }), () =>
                  remove.mutateAsync({ key, id: field.id }),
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
          {t('projects.customFields.new')}
        </Button>
      }
    >
      <Table
        rowKey="id"
        tableLayout="fixed"
        showHeader={false}
        pagination={false}
        dataSource={fields}
        columns={columns}
        locale={{ emptyText: t('projects.customFields.empty') }}
        onRow={(field) => ({ onClick: () => setEditing(field), className: 'cursor-pointer' })}
      />
      {editing && <FieldFormModal projectKey={key} field={editing === 'new' ? null : editing} onClose={() => setEditing(null)} />}
    </SettingsSection>
  )
}

interface OptionForm {
  id?: string
  label: string
  color?: string | Color | null
}

interface FieldForm {
  name: string
  type: FieldType
  maxLength?: number | null
  min?: number | null
  max?: number | null
  options?: OptionForm[]
}

const isSelect = (type: FieldType | undefined) => type === 'single-select' || type === 'multi-select'

/** The config the API takes for the form's type; only what the type uses is sent. */
function toConfig(v: FieldForm): FieldConfig {
  if (v.type === 'text') return v.maxLength ? { maxLength: v.maxLength } : {}
  if (v.type === 'number' || v.type === 'decimal')
    return { ...(v.min != null && { min: v.min }), ...(v.max != null && { max: v.max }) }
  if (isSelect(v.type))
    return {
      options: (v.options ?? []).map((o) => ({
        id: o.id ?? crypto.randomUUID(),
        label: o.label.trim(),
        color: !o.color ? null : typeof o.color === 'string' ? o.color : o.color.toHexString(),
      })),
    }
  return {}
}

/** Name, type (fixed once created) and the type's settings. */
function FieldFormModal({ projectKey, field, onClose }: { projectKey: string; field: CustomFieldDto | null; onClose: () => void }) {
  const { t } = useTranslation()
  const { run } = useProcessActions()
  const [form] = Form.useForm<FieldForm>()
  const create = useCreateField()
  const update = useUpdateField()
  const type = Form.useWatch('type', form) ?? field?.type

  async function save(v: FieldForm) {
    const config = toConfig(v)
    const ok = field
      ? await run(() => update.mutateAsync({ key: projectKey, id: field.id, body: { name: v.name.trim(), config } }), t('projects.process.saved'))
      : await run(() => create.mutateAsync({ key: projectKey, body: { name: v.name.trim(), type: v.type, config } }), t('projects.process.saved'))
    if (ok) onClose()
  }

  return (
    <Modal
      open
      title={field ? t('projects.customFields.edit') : t('projects.customFields.new')}
      okText={t('common.save')}
      cancelText={t('common.cancel')}
      confirmLoading={create.isPending || update.isPending}
      onOk={() => form.submit()}
      onCancel={onClose}
      styles={{ body: { maxHeight: 'calc(100dvh - 260px)', overflowY: 'auto', paddingRight: 8 } }}
    >
      <Form
        form={form}
        layout="vertical"
        onFinish={save}
        initialValues={{ name: field?.name, type: field?.type ?? 'text', ...field?.config, options: field?.config.options ?? [{ label: '' }] }}
      >
        <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
          <Form.Item name="name" label={t('projects.process.name')} rules={[{ required: true, whitespace: true, message: t('projects.process.nameRequired') }]}>
            <Input maxLength={60} autoFocus />
          </Form.Item>
          <Form.Item name="type" label={t('projects.customFields.type')} extra={field ? undefined : t('projects.customFields.typeHint')}>
            <Select disabled={!!field} options={FIELD_TYPES.map((x) => ({ value: x, label: t(`projects.fieldTypes.${x}`) }))} />
          </Form.Item>
        </div>

        {type === 'text' && (
          <Form.Item name="maxLength" label={t('projects.customFields.maxLength')}>
            <InputNumber min={1} max={1000} precision={0} placeholder="255" className="w-full sm:w-40" />
          </Form.Item>
        )}
        {(type === 'number' || type === 'decimal') && (
          <div className="grid grid-cols-2 gap-x-3">
            <Form.Item name="min" label={t('projects.customFields.min')}>
              <InputNumber precision={type === 'number' ? 0 : undefined} className="w-full" />
            </Form.Item>
            <Form.Item name="max" label={t('projects.customFields.max')}>
              <InputNumber precision={type === 'number' ? 0 : undefined} className="w-full" />
            </Form.Item>
          </div>
        )}
        {isSelect(type) && (
          <Form.List
            name="options"
            rules={[
              {
                validator: async (_, options?: OptionForm[]) => {
                  if (!options?.length) throw new Error(t('projects.customFields.optionsRequired'))
                  const labels = options.map((o) => o?.label?.trim().toLowerCase())
                  if (new Set(labels).size !== labels.length) throw new Error(t('projects.customFields.optionsUnique'))
                },
              },
            ]}
          >
            {(items, { add, remove }, { errors }) => (
              <Form.Item label={t('projects.customFields.options')}>
                <div className="flex flex-col gap-2">
                  {items.map((item, i) => (
                    <div key={item.key} className="flex items-start gap-2">
                      <Form.Item name={[item.name, 'color']} noStyle>
                        <ColorPicker format="hex" allowClear />
                      </Form.Item>
                      <Form.Item
                        name={[item.name, 'label']}
                        noStyle
                        rules={[{ required: true, whitespace: true, message: t('projects.customFields.optionRequired') }]}
                      >
                        <Input maxLength={60} className="min-w-0 flex-1" aria-label={t('projects.customFields.optionLabel', { index: i + 1 })} />
                      </Form.Item>
                      <Button
                        type="text"
                        icon={<DeleteOutlined />}
                        aria-label={t('projects.customFields.removeOption', { index: i + 1 })}
                        onClick={() => remove(item.name)}
                      />
                    </div>
                  ))}
                  <Button icon={<PlusOutlined />} onClick={() => add({ label: '' })} className="w-fit">
                    {t('projects.customFields.addOption')}
                  </Button>
                  <Form.ErrorList errors={errors} />
                </div>
              </Form.Item>
            )}
          </Form.List>
        )}
      </Form>
    </Modal>
  )
}
