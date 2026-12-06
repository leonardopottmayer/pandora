import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Form, Input, Modal, Select } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import type { ProjectDetailDto, WorkItemSummaryDto } from '../models'
import { useCreateItem } from '../hooks/useProjects'
import { processLookup } from '../lib/process'
import { ItemTypeMark } from './ProcessMarks'

interface ItemForm {
  itemTypeId: string
  title: string
  parentId?: string
}

interface ItemFormModalProps {
  open: boolean
  detail: ProjectDetailDto
  items: WorkItemSummaryDto[]
  /** Opened from an item's "Add child": the parent is set and the type starts on one it allows. */
  parent: WorkItemSummaryDto | null
  onClose: () => void
  onCreated: (key: string) => void
}

/** A new work item: type, title and parent. The rest is filled in the item's drawer. */
export function ItemFormModal({ open, detail, items, parent, onClose, onCreated }: ItemFormModalProps) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const [form] = Form.useForm<ItemForm>()
  const create = useCreateItem()
  const lookup = processLookup(detail)
  const enabledTypes = detail.types.filter((type) => type.isEnabled)
  const typeId = Form.useWatch('itemTypeId', form)
  const parents = typeId ? lookup.parentsFor(typeId, items) : []

  useEffect(() => {
    if (!open) return
    form.resetFields()
    const typeForParent = parent && enabledTypes.find((type) => type.allowedParentTypeIds.includes(parent.itemTypeId))
    form.setFieldsValue({
      itemTypeId: (typeForParent ?? enabledTypes.find((type) => type.allowedParentTypeIds.length === 0) ?? enabledTypes[0])?.id,
      parentId: typeForParent ? parent!.id : undefined,
    })
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, parent])

  async function save(values: ItemForm) {
    try {
      const item = await create.mutateAsync({
        projectKey: detail.project.key,
        body: { itemTypeId: values.itemTypeId, title: values.title.trim(), parentId: values.parentId ?? null },
      })
      message.success(t('projects.items.created', { key: item.key }))
      onCreated(item.key)
    } catch (err) {
      message.error(toErrorMessage(err, t('projects.items.saveError')))
    }
  }

  return (
    <Modal
      open={open}
      title={t('projects.items.new')}
      okText={t('common.save')}
      cancelText={t('common.cancel')}
      confirmLoading={create.isPending}
      onOk={() => form.submit()}
      onCancel={onClose}
      destroyOnHidden
    >
      <Form form={form} layout="vertical" onFinish={save}>
        <Form.Item name="itemTypeId" label={t('projects.items.type')} rules={[{ required: true }]}>
          <Select
            onChange={() => form.setFieldValue('parentId', undefined)}
            options={enabledTypes.map((type) => ({
              value: type.id,
              label: (
                <span className="flex items-center gap-2">
                  <ItemTypeMark type={type} />
                  {type.name}
                </span>
              ),
            }))}
          />
        </Form.Item>
        <Form.Item name="title" label={t('projects.items.title')} rules={[{ required: true, whitespace: true, message: t('projects.items.titleRequired') }]}>
          <Input maxLength={255} autoFocus />
        </Form.Item>
        {parents.length > 0 && (
          <Form.Item name="parentId" label={t('projects.items.parent')}>
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              options={parents.map((p) => ({ value: p.id, label: `${p.key} · ${p.title}` }))}
            />
          </Form.Item>
        )}
      </Form>
    </Modal>
  )
}
