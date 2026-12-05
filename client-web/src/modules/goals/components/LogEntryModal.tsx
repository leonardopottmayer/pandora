import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { App, DatePicker, Form, Input, InputNumber, Modal, Rate, TimePicker } from 'antd'
import type { Dayjs } from 'dayjs'
import { toErrorMessage } from '@/lib/api/envelope'
import { todayIn } from '@/lib/today'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { useAddEntry } from '../hooks/useGoals'
import { DAY } from '../lib/goals'
import type { GoalDto } from '../models'

interface EntryFormValues {
  day: Dayjs
  time?: Dayjs | null
  value?: number
  note?: string
}

/** Logs one value on any day up to today (GO-3); a check takes no value. */
export function LogEntryModal({ goal, day, onClose }: { goal: GoalDto | null; day?: Dayjs; onClose: () => void }) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const { timeZone } = usePreferences()
  const today = todayIn(timeZone)
  const [form] = Form.useForm<EntryFormValues>()
  const add = useAddEntry()

  useEffect(() => {
    if (!goal) return
    form.resetFields()
    form.setFieldsValue({ day: day ?? todayIn(timeZone) })
  }, [goal, day, form, timeZone])

  async function handleSubmit(values: EntryFormValues) {
    if (!goal) return
    try {
      await add.mutateAsync({
        goalId: goal.id,
        body: {
          occurredOn: values.day.format(DAY),
          occurredAt: values.time ? values.time.format('HH:mm') : null,
          value: goal.kind === 'check' ? null : (values.value ?? null),
          note: values.note?.trim() || null,
        },
      })
      message.success(t('goals.logged'))
      onClose()
    } catch (err) {
      message.error(toErrorMessage(err, t('goals.logError')))
    }
  }

  const valueLabel = goal?.kind === 'duration' ? t('goals.form.minutes') : t('goals.entry.value')

  return (
    <Modal
      open={!!goal}
      title={goal ? t('goals.logTitle', { name: goal.name }) : ''}
      onCancel={onClose}
      onOk={() => form.submit()}
      okText={t('goals.log')}
      okButtonProps={{ loading: add.isPending }}
      cancelText={t('common.cancel')}
    >
      <Form form={form} layout="vertical" onFinish={handleSubmit} requiredMark={false}>
        <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
          <Form.Item name="day" label={t('goals.entry.day')} rules={[{ required: true }]}>
            <DatePicker className="w-full" format="DD/MM/YYYY" allowClear={false} disabledDate={(d) => d.isAfter(today, 'day')} />
          </Form.Item>
          {goal && goal.kind !== 'check' && (
            <Form.Item name="value" label={valueLabel} rules={[{ required: true, message: t('goals.entry.valueRequired') }]}>
              {goal.kind === 'scale' ? (
                <Rate />
              ) : (
                <InputNumber
                  className="!w-full"
                  min={0.0001}
                  precision={goal.kind === 'duration' ? 0 : undefined}
                  suffix={goal.kind === 'duration' ? 'min' : (goal.unit ?? undefined)}
                  autoFocus
                />
              )}
            </Form.Item>
          )}
        </div>
        <details>
          <summary className="mb-3 cursor-pointer select-none">{t('goals.entry.moreOptions')}</summary>
          <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
            <Form.Item name="time" label={t('goals.entry.time')}>
              <TimePicker className="w-full" format="HH:mm" />
            </Form.Item>
          </div>
          <Form.Item name="note" label={t('goals.entry.note')}>
            <Input maxLength={200} />
          </Form.Item>
        </details>
      </Form>
    </Modal>
  )
}
