import { useTranslation } from 'react-i18next'
import { Alert, App, AutoComplete, Button, Drawer, Form, Grid, Select, Space, Typography } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import { useAuth } from '@/modules/identity/context/auth-context'
import type { ProjectDetailDto } from '../models'
import { useItems } from '../hooks/useProjects'
import { useAreas, useIterations, useReleases } from '../hooks/usePlanning'
import { useBulkEdit } from '../hooks/useQueries'
import { CLEAR, bulkPayload, hasChanges, sharedType, type BulkForm } from '../lib/bulk'
import { flattenColumns } from '../lib/boards'
import { iterationOptions } from '../lib/planning'
import { fromFormValue, type CustomFormValue } from '../lib/customFields'
import { StateLabel } from './ProcessMarks'
import { CustomFieldInput } from './CustomFieldInput'

interface BulkEditDrawerProps {
  open: boolean
  detail: ProjectDetailDto
  /** The selected items: their keys, and their types to tell whether the state can change. */
  items: { key: string; itemTypeId: string }[]
  onClose: () => void
  /** After the change went through. */
  onDone: () => void
}

type Values = Omit<BulkForm, 'customValue'> & { customValue?: CustomFormValue }

/** Changes several items at once; only the fields filled in change, and the backend applies all or none. */
export function BulkEditDrawer({ open, detail, items, onClose, onDone }: BulkEditDrawerProps) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const screens = Grid.useBreakpoint()
  const { user } = useAuth()
  const [form] = Form.useForm<Values>()
  const key = detail.project.key
  const bulk = useBulkEdit(key)
  const { data: iterations = [] } = useIterations(key)
  const { data: areas = [] } = useAreas(key)
  const { data: releases = [] } = useReleases(key)
  const { data: projectItems = [] } = useItems(key)
  const type = detail.types.find((x) => x.id === sharedType(items.map((i) => i.itemTypeId)))
  const stateId = Form.useWatch('stateId', form)
  const customFieldId = Form.useWatch('customFieldId', form)
  const customField = detail.fields.find((f) => f.id === customFieldId)
  const typeIds = new Set(items.map((i) => i.itemTypeId))
  const fieldIds = new Set(detail.types.filter((x) => typeIds.has(x.id)).flatMap((x) => x.fields.map((f) => f.fieldId)))
  const reasons = [...new Set(type?.transitions.filter((tr) => tr.toStateId === stateId).flatMap((tr) => tr.reasons) ?? [])]
  const clear = { value: CLEAR, label: t('projects.bulk.clear') }
  const keep = t('projects.bulk.keep')

  async function apply(v: Values) {
    const customValue = customField ? fromFormValue(customField.type, v.customValue) : undefined
    const body = bulkPayload(
      items.map((i) => i.key),
      { ...v, customValue },
      user?.id,
    )
    if (!hasChanges(body)) {
      message.warning(t('projects.bulk.nothing'))
      return
    }
    try {
      const { updated } = await bulk.mutateAsync(body)
      message.success(t('projects.bulk.done', { count: updated }))
      form.resetFields()
      onDone()
    } catch (err) {
      // The backend names the first item it refused.
      message.error(toErrorMessage(err, t('projects.bulk.error')))
    }
  }

  const select = (name: keyof Values, label: string, options: { value: string | number; label: string }[]) => (
    <Form.Item name={name} label={label}>
      <Select allowClear placeholder={keep} showSearch={{ optionFilterProp: 'label' }} options={options} />
    </Form.Item>
  )

  return (
    <Drawer
      open={open}
      onClose={onClose}
      size={screens.md ? 520 : '100%'}
      title={t('projects.bulk.title')}
      destroyOnHidden
      footer={
        <div className="flex justify-end">
          <Space>
            <Button onClick={onClose}>{t('common.cancel')}</Button>
            <Button type="primary" loading={bulk.isPending} onClick={() => form.submit()}>
              {t('projects.bulk.apply')}
            </Button>
          </Space>
        </div>
      }
    >
      <Typography.Paragraph type="secondary">{t('projects.bulk.count', { count: items.length })}</Typography.Paragraph>
      <Form form={form} layout="vertical" onFinish={apply}>
        {type ? (
          <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
            <Form.Item name="stateId" label={t('projects.fields.state')}>
              <Select
                allowClear
                placeholder={keep}
                onChange={() => form.setFieldValue('reason', undefined)}
                options={type.states.map((s) => ({ value: s.id, label: <StateLabel state={s} /> }))}
              />
            </Form.Item>
            {stateId && (
              <Form.Item name="reason" label={t('projects.fields.reason')}>
                <AutoComplete allowClear options={reasons.map((r) => ({ value: r, label: r }))} />
              </Form.Item>
            )}
          </div>
        ) : (
          <Alert className="mb-4" type="info" showIcon title={t('projects.bulk.stateHidden')} />
        )}
        <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
          {select('assignee', t('projects.fields.assignee'), [{ value: 'me', label: t('projects.bulk.me') }, clear])}
          {select('priority', t('projects.fields.priority'), [clear, ...[1, 2, 3, 4].map((p) => ({ value: p, label: t(`projects.priorities.${p}`) }))])}
          {select('iterationId', t('projects.fields.iteration'), [clear, ...iterationOptions(iterations, null).filter((o) => !o.disabled)])}
          {select('areaId', t('projects.fields.area'), [clear, ...flattenColumns(areas).map(({ column: a }) => ({ value: a.id, label: a.path }))])}
          {select('releaseId', t('projects.fields.release'), [clear, ...releases.map((r) => ({ value: r.id, label: r.name }))])}
          {select('parentKey', t('projects.fields.parent'), [clear, ...projectItems.map((i) => ({ value: i.key, label: `${i.key} · ${i.title}` }))])}
          <Form.Item name="addTags" label={t('projects.bulk.addTags')}>
            <Select mode="tags" tokenSeparators={[',']} open={false} suffix={null} />
          </Form.Item>
          <Form.Item name="removeTags" label={t('projects.bulk.removeTags')}>
            <Select mode="tags" tokenSeparators={[',']} open={false} suffix={null} />
          </Form.Item>
          <Form.Item name="customFieldId" label={t('projects.bulk.customField')}>
            <Select
              allowClear
              placeholder={keep}
              onChange={() => form.setFieldValue('customValue', undefined)}
              options={detail.fields.filter((f) => fieldIds.has(f.id)).map((f) => ({ value: f.id, label: f.name }))}
            />
          </Form.Item>
          {customField && (
            <Form.Item name="customValue" label={t('projects.bulk.customValue')}>
              <CustomFieldInput field={customField} />
            </Form.Item>
          )}
        </div>
      </Form>
    </Drawer>
  )
}
