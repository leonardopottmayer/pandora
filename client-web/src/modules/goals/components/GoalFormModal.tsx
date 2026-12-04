import { useEffect, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Checkbox, ColorPicker, DatePicker, Form, Input, InputNumber, Modal, Segmented, Select, Switch, Typography, theme } from 'antd'
import type { Color } from 'antd/es/color-picker'
import dayjs, { type Dayjs } from 'dayjs'
import { toErrorMessage } from '@/lib/api/envelope'
import { todayIn } from '@/lib/today'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { useCreateGoal, useUpdateGoal } from '../hooks/useGoals'
import { GOAL_ICONS } from '../lib/icons'
import { useGoalFormat } from '../hooks/useGoalFormat'
import { DAY, isSum, targetFrom, targetOn } from '../lib/goals'
import {
  EVERY_DAY, GOAL_DISPLAYS, GOAL_KINDS, GOAL_PERIODS,
  type GoalDisplay, type GoalDto, type GoalKind, type GoalPeriod, type GoalRule, type GoalShape,
} from '../models'

interface GoalFormValues {
  name: string
  kind: GoalKind
  shape: GoalShape
  rule: GoalRule
  period: GoalPeriod
  unit?: string
  target?: number
  targetMax?: number
  deadline?: Dayjs
  weekdays: number[]
  pace: boolean
  display: GoalDisplay
  color?: string | Color
  icon?: string
}

const ALL_DAYS = [0, 1, 2, 3, 4, 5, 6]

function FormGroup({ title, children }: { title: string; children: ReactNode }) {
  const { token } = theme.useToken()
  return (
    <section className="mb-2">
      <div
        className="mb-3 pb-1 text-xs font-semibold uppercase tracking-wider"
        style={{ color: token.colorTextSecondary, borderBottom: `1px solid ${token.colorBorderSecondary}` }}
      >
        {title}
      </div>
      <div className="grid grid-cols-1 gap-x-4 sm:grid-cols-2">{children}</div>
    </section>
  )
}

/** New goal, or a change to what GO-2 allows; kind, shape, rule and period are fixed once created. */
export function GoalFormModal({ open, goal, onClose }: { open: boolean; goal: GoalDto | null; onClose: () => void }) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const { timeZone, weekStartsOn } = usePreferences()
  const today = todayIn(timeZone)
  const [form] = Form.useForm<GoalFormValues>()
  const create = useCreateGoal()
  const update = useUpdateGoal()
  const f = useGoalFormat()

  const kind = Form.useWatch('kind', form) ?? 'quantity'
  const shape = Form.useWatch('shape', form) ?? 'recurring'
  const rule = Form.useWatch('rule', form) ?? 'at-least'
  const period = Form.useWatch('period', form) ?? 'day'
  const unit = Form.useWatch('unit', form)
  const target = Form.useWatch('target', form)
  const targetMax = Form.useWatch('targetMax', form)
  const deadline = Form.useWatch('deadline', form)
  const weekdays = Form.useWatch('weekdays', form) ?? ALL_DAYS

  const recurring = shape === 'recurring'
  const dailyCheck = recurring && kind === 'check' && period === 'day'
  const from = goal ? targetFrom(goal, today, weekStartsOn) : null

  useEffect(() => {
    if (!open) return
    form.resetFields()
    if (!goal) return
    const current = targetOn(goal, todayIn(timeZone).format(DAY))
    form.setFieldsValue({
      name: goal.name, kind: goal.kind, shape: goal.shape, rule: goal.rule, period: goal.period ?? 'day',
      unit: goal.unit ?? undefined, target: current.target, targetMax: current.targetMax ?? undefined,
      deadline: goal.deadline ? dayjs(goal.deadline) : undefined,
      weekdays: ALL_DAYS.filter((i) => goal.weekdays & (1 << i)), pace: goal.pace, display: goal.display,
      color: goal.color ?? undefined, icon: goal.icon ?? undefined,
    })
  }, [open, goal, form, timeZone])

  async function handleSubmit(v: GoalFormValues) {
    const rec = v.shape === 'recurring'
    const color = !v.color ? null : (typeof v.color === 'string' ? v.color : v.color.toHexString()).slice(0, 7)
    const settings = {
      name: v.name.trim(),
      unit: v.kind === 'quantity' || v.kind === 'value' ? v.unit?.trim() || null : null,
      color,
      icon: v.icon ?? null,
      weekdays: rec && v.period === 'day' ? v.weekdays.reduce((m, i) => m | (1 << i), 0) : EVERY_DAY,
      pace: v.pace,
      display: v.display,
      deadline: rec ? null : v.deadline!.format(DAY),
      target: dailyCheck ? 1 : v.target!,
      targetMax: rec && v.rule === 'between' ? v.targetMax! : null,
    }
    try {
      if (goal) await update.mutateAsync({ id: goal.id, body: { ...settings, targetFrom: from! } })
      else
        await create.mutateAsync({
          ...settings,
          kind: v.kind,
          shape: v.shape,
          rule: rec ? v.rule : 'reach',
          period: rec ? v.period : null,
        })
      message.success(t(goal ? 'goals.saved' : 'goals.created'))
      onClose()
    } catch (err) {
      message.error(toErrorMessage(err, t('goals.saveError')))
    }
  }

  const fixed = !!goal
  const valueSuffix = kind === 'duration' ? 'min' : kind === 'check' ? t('goals.form.days') : kind === 'scale' ? '/5' : unit || undefined
  const targetInput = <InputNumber className="!w-full" min={kind === 'scale' ? 1 : 0.0001} max={kind === 'scale' ? 5 : undefined} suffix={valueSuffix} />
  const preview = f.sentence(
    { kind, rule: recurring ? rule : 'reach', period: recurring ? period : null, unit: unit ?? null, deadline: deadline?.format(DAY) ?? null, weekdays: weekdays.reduce((m, i) => m | (1 << i), 0) || EVERY_DAY },
    dailyCheck ? 1 : (target ?? null),
    targetMax ?? null,
  )

  return (
    <Modal
      open={open}
      title={goal ? t('goals.editTitle') : t('goals.newTitle')}
      width={720}
      onCancel={onClose}
      onOk={() => form.submit()}
      okButtonProps={{ loading: create.isPending || update.isPending }}
      okText={t('common.save')}
      cancelText={t('common.cancel')}
      styles={{ body: { maxHeight: 'calc(100dvh - 260px)', overflowY: 'auto', paddingRight: 8 } }}
    >
      <Form
        form={form}
        layout="vertical"
        onFinish={handleSubmit}
        requiredMark={false}
        initialValues={{ kind: 'quantity', shape: 'recurring', rule: 'at-least', period: 'day', weekdays: ALL_DAYS, pace: true, display: 'ring' }}
      >
        <FormGroup title={t('goals.form.what')}>
          <Form.Item name="name" label={t('goals.form.name')} rules={[{ required: true, whitespace: true, message: t('goals.form.nameRequired') }]}>
            <Input maxLength={80} placeholder={t('goals.form.namePlaceholder')} autoFocus />
          </Form.Item>
          <Form.Item name="kind" label={t('goals.form.kind')} extra={t(`goals.kindHints.${kind}`)}>
            <Select
              disabled={fixed}
              options={GOAL_KINDS.map((k) => ({ value: k, label: t(`goals.kinds.${k}`) }))}
              onChange={(k: GoalKind) => k === 'scale' && form.setFieldValue('shape', 'recurring')}
            />
          </Form.Item>
          {(kind === 'quantity' || kind === 'value') && (
            <Form.Item name="unit" label={t('goals.form.unit')}>
              <Input maxLength={20} placeholder={t('goals.form.unitPlaceholder')} />
            </Form.Item>
          )}
        </FormGroup>

        <FormGroup title={t('goals.form.rule')}>
          <Form.Item name="shape" label={t('goals.form.shape')}>
            <Segmented
              block
              disabled={fixed}
              options={[
                { value: 'recurring', label: t('goals.shapes.recurring') },
                { value: 'deadline', label: t('goals.shapes.deadline'), disabled: kind === 'scale' },
              ]}
            />
          </Form.Item>
          {recurring ? (
            <Form.Item name="period" label={t('goals.form.period')}>
              <Select disabled={fixed} options={GOAL_PERIODS.map((p) => ({ value: p, label: t(`goals.periods.${p}`) }))} />
            </Form.Item>
          ) : (
            <Form.Item
              name="deadline"
              label={t('goals.form.deadline')}
              rules={[{ required: true, message: t('goals.form.deadlineRequired') }]}
            >
              <DatePicker className="w-full" format="DD/MM/YYYY" disabledDate={(d) => !d.isAfter(goal ? dayjs(goal.startsOn) : today, 'day')} />
            </Form.Item>
          )}
          {recurring && !dailyCheck && (
            <Form.Item name="rule" label={t('goals.form.ruleField')}>
              <Select
                disabled={fixed}
                options={(['at-least', 'at-most', 'between'] as const).map((r) => ({ value: r, label: t(`goals.rules.${r}`) }))}
              />
            </Form.Item>
          )}
          {!dailyCheck && (
            <Form.Item
              name="target"
              label={recurring && rule === 'between' ? t('goals.form.from') : t('goals.form.target')}
              rules={[{ required: true, message: t('goals.form.targetRequired') }]}
              extra={goal && from && from > goal.startsOn ? t('goals.form.targetChange', { date: dayjs(from).format('DD/MM/YYYY') }) : undefined}
            >
              {targetInput}
            </Form.Item>
          )}
          {recurring && rule === 'between' && !dailyCheck && (
            <Form.Item
              name="targetMax"
              label={t('goals.form.to')}
              dependencies={['target']}
              rules={[
                { required: true, message: t('goals.form.targetRequired') },
                ({ getFieldValue }) => ({
                  validator: (_, v) => (v == null || v > getFieldValue('target') ? Promise.resolve() : Promise.reject(new Error(t('goals.form.maxAboveMin')))),
                }),
              ]}
            >
              {targetInput}
            </Form.Item>
          )}
          {recurring && period === 'day' && (
            <Form.Item
              name="weekdays"
              label={t('goals.form.weekdays')}
              className="sm:col-span-2"
              rules={[{ type: 'array', min: 1, message: t('goals.form.weekdaysRequired') }]}
            >
              <Checkbox.Group options={ALL_DAYS.map((i) => ({ value: i, label: t(`goals.wd.${i}`) }))} />
            </Form.Item>
          )}
          {recurring && period !== 'day' && isSum(kind) && (
            <Form.Item name="pace" label={t('goals.form.pace')} valuePropName="checked" extra={t('goals.form.paceExtra')} className="sm:col-span-2">
              <Switch />
            </Form.Item>
          )}
        </FormGroup>

        <FormGroup title={t('goals.form.show')}>
          <Form.Item name="display" label={t('goals.form.display')}>
            <Select options={GOAL_DISPLAYS.filter((d) => recurring || d !== 'streak').map((d) => ({ value: d, label: t(`goals.displays.${d}`) }))} />
          </Form.Item>
          <Form.Item name="icon" label={t('goals.form.icon')}>
            <Select
              allowClear
              placeholder={t('goals.form.iconByKind')}
              options={Object.entries(GOAL_ICONS).map(([key, icon]) => ({ value: key, label: <span className="text-base">{icon}</span> }))}
            />
          </Form.Item>
          <Form.Item name="color" label={t('goals.form.color')}>
            <ColorPicker format="hex" disabledAlpha />
          </Form.Item>
        </FormGroup>

        <Typography.Text type="secondary">{fixed ? `${preview} · ${t('goals.form.fixedHint')}` : preview}</Typography.Text>
      </Form>
    </Modal>
  )
}
