import { useEffect, useRef } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Button, DatePicker, Form, Input, InputNumber, Select } from 'antd'
import dayjs, { type Dayjs } from 'dayjs'
import { toErrorMessage } from '@/lib/api/envelope'
import type { ProjectDetailDto, WorkItemDto, WorkItemSummaryDto } from '../models'
import { useUpdateItem } from '../hooks/useProjects'
import { processLookup } from '../lib/process'
import { subtreeIds } from '../lib/tree'
import { ItemTypeMark, StateLabel } from './ProcessMarks'
import { RichTextEditor } from './RichTextEditor'

interface DetailsForm {
  title: string
  itemTypeId: string
  stateId: string
  parentId?: string | null
  priority?: number | null
  storyPoints?: number | null
  originalWork?: number | null
  remainingWork?: number | null
  completedWork?: number | null
  startDate?: Dayjs | null
  dueDate?: Dayjs | null
  targetDate?: Dayjs | null
  tags?: string[]
}

const day = (v: string | null) => (v ? dayjs(v) : null)
const iso = (v: Dayjs | null | undefined) => (v ? v.format('YYYY-MM-DD') : null)

/** Every field of the item, edited in place; Save sends them all with the version they were loaded with. */
export function ItemDetailsTab({ item, detail, items, readOnly }: { item: WorkItemDto; detail: ProjectDetailDto; items: WorkItemSummaryDto[]; readOnly: boolean }) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const [form] = Form.useForm<DetailsForm>()
  const update = useUpdateItem()
  const lookup = processLookup(detail)
  const description = useRef(item.description)
  const criteria = useRef(item.acceptanceCriteria)
  const typeId = Form.useWatch('itemTypeId', form) ?? item.itemTypeId
  const type = lookup.types.get(typeId)
  const excluded = subtreeIds(items, item.id)
  const parents = lookup.parentsFor(typeId, items).filter((p) => !excluded.has(p.id))

  useEffect(() => {
    description.current = item.description
    criteria.current = item.acceptanceCriteria
    form.setFieldsValue({
      title: item.title,
      itemTypeId: item.itemTypeId,
      stateId: item.stateId,
      parentId: item.parentId,
      priority: item.priority,
      storyPoints: item.storyPoints,
      originalWork: item.originalWork,
      remainingWork: item.remainingWork,
      completedWork: item.completedWork,
      startDate: day(item.startDate),
      dueDate: day(item.dueDate),
      targetDate: day(item.targetDate),
      tags: item.tags,
    })
  }, [item, form])

  async function save(v: DetailsForm) {
    try {
      await update.mutateAsync({
        key: item.key,
        body: {
          version: item.version,
          itemTypeId: v.itemTypeId,
          stateId: v.stateId,
          parentId: v.parentId ?? null,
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
        },
      })
      message.success(t('projects.items.updated'))
    } catch (err) {
      // A stale version comes back as the backend's own message: reload and try again.
      message.error(toErrorMessage(err, t('projects.items.saveError')))
    }
  }

  const number = (name: keyof DetailsForm, label: string) => (
    <Form.Item name={name} label={label}>
      <InputNumber min={0} step={0.5} className="w-full" />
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
              form.setFieldsValue({ stateId: next?.states[0]?.id, parentId: undefined })
            }}
            options={detail.types
              .filter((x) => x.isEnabled || x.id === item.itemTypeId)
              .map((x) => ({ value: x.id, label: <span className="flex items-center gap-2"><ItemTypeMark type={x} />{x.name}</span> }))}
          />
        </Form.Item>
        <Form.Item name="stateId" label={t('projects.items.state')}>
          <Select options={(type?.states ?? []).map((s) => ({ value: s.id, label: <StateLabel state={s} /> }))} />
        </Form.Item>
        <Form.Item name="parentId" label={t('projects.items.parent')}>
          <Select
            allowClear
            showSearch
            optionFilterProp="label"
            placeholder={parents.length ? undefined : t('projects.items.noParent')}
            options={parents.map((p) => ({ value: p.id, label: `${p.key} · ${p.title}` }))}
          />
        </Form.Item>
        <Form.Item name="priority" label={t('projects.items.priority')}>
          <Select allowClear options={[1, 2, 3, 4].map((p) => ({ value: p, label: t(`projects.priorities.${p}`) }))} />
        </Form.Item>
      </div>

      <Form.Item label={t('projects.items.description')}>
        <RichTextEditor docId={`${item.key}-description`} value={item.description} editable={!readOnly} onChange={(json) => (description.current = json)} />
      </Form.Item>
      <Form.Item label={t('projects.items.acceptanceCriteria')}>
        <RichTextEditor docId={`${item.key}-criteria`} value={item.acceptanceCriteria} editable={!readOnly} minHeight={80} onChange={(json) => (criteria.current = json)} />
      </Form.Item>

      <div className="grid grid-cols-2 gap-x-3 sm:grid-cols-4">
        {number('storyPoints', t('projects.items.storyPoints'))}
        {number('originalWork', t('projects.items.originalWork'))}
        {number('remainingWork', t('projects.items.remainingWork'))}
        {number('completedWork', t('projects.items.completedWork'))}
      </div>
      <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-3">
        <Form.Item name="startDate" label={t('projects.items.startDate')}>
          <DatePicker className="w-full" format="DD/MM/YYYY" />
        </Form.Item>
        <Form.Item name="dueDate" label={t('projects.items.dueDate')}>
          <DatePicker className="w-full" format="DD/MM/YYYY" />
        </Form.Item>
        <Form.Item name="targetDate" label={t('projects.items.targetDate')}>
          <DatePicker className="w-full" format="DD/MM/YYYY" />
        </Form.Item>
      </div>
      <Form.Item name="tags" label={t('projects.items.tags')}>
        <Select mode="tags" tokenSeparators={[',']} open={false} suffix={null} />
      </Form.Item>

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
