import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Form, Input, Modal, Select } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import type { ProjectDetailDto, WorkItemSummaryDto } from '../models'
import { useCreateItem } from '../hooks/useProjects'
import { useAreas, useIterations, useReleases } from '../hooks/usePlanning'
import { iterationOptions } from '../lib/planning'
import { flattenColumns } from '../lib/boards'
import { processLookup } from '../lib/process'
import { fromFormValue, toFormValue, typeFields, type CustomFormValue } from '../lib/customFields'
import { ItemTypeMark } from './ProcessMarks'
import { CustomFieldItem } from './CustomFieldInput'

interface ItemForm {
  itemTypeId: string
  title: string
  parentId?: string
  iterationId?: string
  areaId?: string
  releaseId?: string
  custom?: Record<string, CustomFormValue>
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
  const { data: iterations = [] } = useIterations(detail.project.key)
  const { data: areas = [] } = useAreas(detail.project.key)
  const { data: releases = [] } = useReleases(detail.project.key)
  const lookup = processLookup(detail)
  const enabledTypes = detail.types.filter((type) => type.isEnabled)
  const typeId = Form.useWatch('itemTypeId', form)
  const parents = typeId ? lookup.parentsFor(typeId, items) : []
  const custom = typeFields(lookup.types.get(typeId), detail.fields)
  // A type's fields start on its defaults.
  const defaults = (id: string | undefined) =>
    Object.fromEntries(typeFields(id ? lookup.types.get(id) : undefined, detail.fields).map((tf) => [tf.fieldId, toFormValue(tf.field.type, tf.defaultValue)]))

  useEffect(() => {
    if (!open) return
    form.resetFields()
    const typeForParent = parent && enabledTypes.find((type) => type.allowedParentTypeIds.includes(parent.itemTypeId))
    const itemTypeId = (typeForParent ?? enabledTypes.find((type) => type.allowedParentTypeIds.length === 0) ?? enabledTypes[0])?.id
    form.setFieldsValue({ itemTypeId, parentId: typeForParent ? parent!.id : undefined, custom: defaults(itemTypeId) })
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, parent])

  async function save(values: ItemForm) {
    // Every field of the type is sent, null included, so one the user cleared doesn't fall back to its default.
    const customValues = Object.fromEntries(custom.map((tf) => [tf.fieldId, fromFormValue(tf.field.type, values.custom?.[tf.fieldId])]))
    try {
      const item = await create.mutateAsync({
        projectKey: detail.project.key,
        body: {
          itemTypeId: values.itemTypeId,
          title: values.title.trim(),
          parentId: values.parentId ?? null,
          iterationId: values.iterationId ?? null,
          areaId: values.areaId ?? null,
          releaseId: values.releaseId ?? null,
          // The type's description template is where a new item's description starts.
          description: lookup.types.get(values.itemTypeId)?.descriptionTemplate ?? null,
          custom: customValues,
        },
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
      styles={{ body: { maxHeight: 'calc(100dvh - 260px)', overflowY: 'auto', paddingRight: 8 } }}
    >
      <Form form={form} layout="vertical" onFinish={save}>
        <Form.Item name="itemTypeId" label={t('projects.items.type')} rules={[{ required: true }]}>
          <Select
            onChange={(id: string) => {
              // Keep the chosen parent when the new type may sit under it too.
              const parentId: string | undefined = form.getFieldValue('parentId')
              const keep = parentId && lookup.parentsFor(id, items).some((p) => p.id === parentId)
              form.setFieldsValue({ parentId: keep ? parentId : undefined, custom: defaults(id) })
            }}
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
        {iterations.length > 0 && (
          <Form.Item name="iterationId" label={t('projects.fields.iteration')}>
            <Select allowClear showSearch={{ optionFilterProp: 'label' }} options={iterationOptions(iterations, null)} />
          </Form.Item>
        )}
        {areas.length > 0 && (
          <Form.Item name="areaId" label={t('projects.fields.area')}>
            <Select allowClear showSearch={{ optionFilterProp: 'label' }} options={flattenColumns(areas).map(({ column: a }) => ({ value: a.id, label: a.path }))} />
          </Form.Item>
        )}
        {releases.length > 0 && (
          <Form.Item name="releaseId" label={t('projects.fields.release')}>
            <Select allowClear showSearch={{ optionFilterProp: 'label' }} options={releases.map((r) => ({ value: r.id, label: r.name }))} />
          </Form.Item>
        )}
        {custom.map((tf) => (
          <CustomFieldItem key={tf.fieldId} tf={tf} />
        ))}
      </Form>
    </Modal>
  )
}
