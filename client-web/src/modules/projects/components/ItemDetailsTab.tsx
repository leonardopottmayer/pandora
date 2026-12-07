import { useEffect, useRef } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Button, DatePicker, Form, Input, InputNumber, Select } from 'antd'
import dayjs, { type Dayjs } from 'dayjs'
import { toErrorMessage } from '@/lib/api/envelope'
import type { CustomValue, ItemTypeDto, ProjectDetailDto, WorkItemDto, WorkItemSummaryDto } from '../models'
import { useUpdateItem } from '../hooks/useProjects'
import { useAreas, useIterations, useReleases } from '../hooks/usePlanning'
import { iterationOptions } from '../lib/planning'
import { flattenColumns } from '../lib/boards'
import { allowedStates, processLookup, reasonsFor } from '../lib/process'
import { changedCustom, fromFormValue, toFormValue, typeFields, type CustomFormValue } from '../lib/customFields'
import { subtreeIds } from '../lib/tree'
import { ItemTypeMark, StateLabel } from './ProcessMarks'
import { RichTextEditor } from './RichTextEditor'
import { CustomFieldItem } from './CustomFieldInput'

interface DetailsForm {
  title: string
  itemTypeId: string
  stateId: string
  reason?: string | null
  parentId?: string | null
  iterationId?: string | null
  areaId?: string | null
  releaseId?: string | null
  priority?: number | null
  storyPoints?: number | null
  originalWork?: number | null
  remainingWork?: number | null
  completedWork?: number | null
  startDate?: Dayjs | null
  dueDate?: Dayjs | null
  targetDate?: Dayjs | null
  tags?: string[]
  custom?: Record<string, CustomFormValue>
}

const day = (v: string | null) => (v ? dayjs(v) : null)
const iso = (v: Dayjs | null | undefined) => (v ? v.format('YYYY-MM-DD') : null)

/** The type's custom values for the form: the item's own, else the type's default. */
function customFormValues(type: ItemTypeDto | undefined, detail: ProjectDetailDto, custom: Record<string, CustomValue>) {
  return Object.fromEntries(
    typeFields(type, detail.fields).map((tf) => [tf.fieldId, toFormValue(tf.field.type, custom[tf.fieldId] ?? tf.defaultValue)]),
  )
}

/** Every field of the item, edited in place; Save sends them all with the version they were loaded with. */
export function ItemDetailsTab({ item, detail, items, readOnly }: { item: WorkItemDto; detail: ProjectDetailDto; items: WorkItemSummaryDto[]; readOnly: boolean }) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const [form] = Form.useForm<DetailsForm>()
  const update = useUpdateItem()
  const { data: iterations = [] } = useIterations(detail.project.key)
  const { data: areas = [] } = useAreas(detail.project.key)
  const { data: releases = [] } = useReleases(detail.project.key)
  const lookup = processLookup(detail)
  const description = useRef(item.description)
  const criteria = useRef(item.acceptanceCriteria)
  const typeId = Form.useWatch('itemTypeId', form) ?? item.itemTypeId
  const stateId = Form.useWatch('stateId', form) ?? item.stateId
  const type = lookup.types.get(typeId)
  // Moving to another type starts its workflow over, so any of its states is allowed.
  const fromStateId = typeId === item.itemTypeId ? item.stateId : null
  const states = allowedStates(type, fromStateId)
  const reasons = reasonsFor(type, fromStateId, stateId)
  const hidden = new Set(type?.hiddenSystemFields ?? [])
  const shows = (field: string) => !hidden.has(field)
  const custom = typeFields(type, detail.fields)
  const excluded = subtreeIds(items, item.id)
  const parents = lookup.parentsFor(typeId, items).filter((p) => !excluded.has(p.id))

  useEffect(() => {
    description.current = item.description
    criteria.current = item.acceptanceCriteria
    form.setFieldsValue({
      title: item.title,
      itemTypeId: item.itemTypeId,
      stateId: item.stateId,
      reason: null,
      parentId: item.parentId,
      iterationId: item.iterationId,
      areaId: item.areaId,
      releaseId: item.releaseId,
      priority: item.priority,
      storyPoints: item.storyPoints,
      originalWork: item.originalWork,
      remainingWork: item.remainingWork,
      completedWork: item.completedWork,
      startDate: day(item.startDate),
      dueDate: day(item.dueDate),
      targetDate: day(item.targetDate),
      tags: item.tags,
      custom: customFormValues(lookup.types.get(item.itemTypeId), detail, item.custom),
    })
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [item, form])

  async function save() {
    // The whole store, so the fields the type hides keep their values.
    const v = form.getFieldsValue(true) as DetailsForm
    const nextCustom = Object.fromEntries(custom.map((tf) => [tf.fieldId, fromFormValue(tf.field.type, v.custom?.[tf.fieldId])]))
    try {
      await update.mutateAsync({
        key: item.key,
        body: {
          version: item.version,
          itemTypeId: v.itemTypeId,
          stateId: v.stateId,
          // The same state keeps its reason; a move with reasons sends the chosen one.
          reason: v.stateId === item.stateId && v.itemTypeId === item.itemTypeId ? item.reason : (v.reason ?? null),
          parentId: v.parentId ?? null,
          iterationId: v.iterationId ?? null,
          areaId: v.areaId ?? null,
          releaseId: v.releaseId ?? null,
          title: v.title.trim(),
          description: description.current,
          acceptanceCriteria: criteria.current,
          priority: v.priority ?? null,
          assigneeId: item.assigneeId,
          storyPoints: v.storyPoints ?? null,
          originalWork: v.originalWork ?? null,
          remainingWork: v.remainingWork ?? null,
          completedWork: v.completedWork ?? null,
          startDate: iso(v.startDate),
          dueDate: iso(v.dueDate),
          targetDate: iso(v.targetDate),
          tags: v.tags ?? [],
          custom: changedCustom(item.custom, nextCustom),
        },
      })
      message.success(t('projects.items.updated'))
    } catch (err) {
      // A stale version comes back as the backend's own message: reload and try again.
      message.error(toErrorMessage(err, t('projects.items.saveError')))
    }
  }

  const number = (name: keyof DetailsForm, label: string) =>
    shows(name) && (
      <Form.Item name={name} label={label}>
        <InputNumber min={0} step={0.5} className="w-full" />
      </Form.Item>
    )

  const date = (name: keyof DetailsForm, label: string) =>
    shows(name) && (
      <Form.Item name={name} label={label}>
        <DatePicker className="w-full" format="DD/MM/YYYY" />
      </Form.Item>
    )

  return (
    <Form form={form} layout="vertical" onFinish={save} disabled={readOnly}>
      <Form.Item name="title" label={t('projects.items.title')} rules={[{ required: true, whitespace: true, message: t('projects.items.titleRequired') }]}>
        <Input maxLength={255} />
      </Form.Item>
      <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
        <Form.Item name="itemTypeId" label={t('projects.items.type')}>
          <Select
            onChange={(id: string) => {
              const next = lookup.types.get(id)
              form.setFieldsValue({
                stateId: next?.states[0]?.id,
                reason: null,
                parentId: undefined,
                custom: customFormValues(next, detail, item.custom),
              })
            }}
            options={detail.types
              .filter((x) => x.isEnabled || x.id === item.itemTypeId)
              .map((x) => ({ value: x.id, label: <span className="flex items-center gap-2"><ItemTypeMark type={x} />{x.name}</span> }))}
          />
        </Form.Item>
        <Form.Item
          name="stateId"
          label={t('projects.items.state')}
          extra={stateId === item.stateId && item.reason ? t('projects.items.reasonShown', { reason: item.reason }) : undefined}
        >
          <Select
            onChange={() => form.setFieldValue('reason', null)}
            options={states.map((s) => ({ value: s.id, label: <StateLabel state={s} /> }))}
          />
        </Form.Item>
        {reasons.length > 0 && (
          <Form.Item name="reason" label={t('projects.items.reason')}>
            <Select allowClear options={reasons.map((r) => ({ value: r, label: r }))} />
          </Form.Item>
        )}
        <Form.Item name="parentId" label={t('projects.items.parent')}>
          <Select
            allowClear
            showSearch
            optionFilterProp="label"
            placeholder={parents.length ? undefined : t('projects.items.noParent')}
            options={parents.map((p) => ({ value: p.id, label: `${p.key} · ${p.title}` }))}
          />
        </Form.Item>
        <Form.Item name="iterationId" label={t('projects.fields.iteration')}>
          <Select allowClear showSearch={{ optionFilterProp: 'label' }} options={iterationOptions(iterations, item.iterationId)} />
        </Form.Item>
        <Form.Item name="areaId" label={t('projects.fields.area')}>
          <Select allowClear showSearch={{ optionFilterProp: 'label' }} options={flattenColumns(areas).map(({ column: a }) => ({ value: a.id, label: a.path }))} />
        </Form.Item>
        <Form.Item name="releaseId" label={t('projects.fields.release')}>
          <Select allowClear showSearch={{ optionFilterProp: 'label' }} options={releases.map((r) => ({ value: r.id, label: r.name }))} />
        </Form.Item>
        {shows('priority') && (
          <Form.Item name="priority" label={t('projects.items.priority')}>
            <Select allowClear options={[1, 2, 3, 4].map((p) => ({ value: p, label: t(`projects.priorities.${p}`) }))} />
          </Form.Item>
        )}
      </div>

      {shows('description') && (
        <Form.Item label={t('projects.items.description')}>
          <RichTextEditor docId={`${item.key}-description`} value={item.description} editable={!readOnly} onChange={(json) => (description.current = json)} />
        </Form.Item>
      )}
      {shows('acceptanceCriteria') && (
        <Form.Item label={t('projects.items.acceptanceCriteria')}>
          <RichTextEditor docId={`${item.key}-criteria`} value={item.acceptanceCriteria} editable={!readOnly} minHeight={80} onChange={(json) => (criteria.current = json)} />
        </Form.Item>
      )}

      <div className="grid grid-cols-2 gap-x-3 sm:grid-cols-4">
        {number('storyPoints', t('projects.items.storyPoints'))}
        {number('originalWork', t('projects.items.originalWork'))}
        {number('remainingWork', t('projects.items.remainingWork'))}
        {number('completedWork', t('projects.items.completedWork'))}
      </div>
      <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-3">
        {date('startDate', t('projects.items.startDate'))}
        {date('dueDate', t('projects.items.dueDate'))}
        {date('targetDate', t('projects.items.targetDate'))}
      </div>
      {shows('tags') && (
        <Form.Item name="tags" label={t('projects.items.tags')}>
          <Select mode="tags" tokenSeparators={[',']} open={false} suffix={null} />
        </Form.Item>
      )}

      {custom.length > 0 && (
        <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
          {custom.map((tf) => (
            <CustomFieldItem key={tf.fieldId} tf={tf} />
          ))}
        </div>
      )}

      {!readOnly && (
        <div className="flex justify-end">
          <Button type="primary" htmlType="submit" loading={update.isPending}>
            {t('common.save')}
          </Button>
        </div>
      )}
    </Form>
  )
}
