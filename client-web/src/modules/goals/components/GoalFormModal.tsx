import { useEffect, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Checkbox, ColorPicker, DatePicker, Form, Input, InputNumber, Modal, Segmented, Select, Switch, Typography, theme } from 'antd'
import type { Color } from 'antd/es/color-picker'
import dayjs, { type Dayjs } from 'dayjs'
import { toErrorMessage } from '@/lib/api/envelope'
import { todayIn } from '@/lib/today'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { useCreateGoal, useGoalSources, useUpdateGoal } from '../hooks/useGoals'
import { GOAL_ICONS } from '../lib/icons'
import { useGoalFormat } from '../hooks/useGoalFormat'
import { DAY, hasShortcuts, isSum, targetFrom, targetOn } from '../lib/goals'
import {
  EVERY_DAY, GOAL_DISPLAYS, GOAL_KINDS, GOAL_PERIODS, GOAL_SOURCES,
  type GoalDisplay, type GoalDto, type GoalKind, type GoalPeriod, type GoalRule, type GoalShape, type GoalSource,
} from '../models'

interface GoalFormValues {
  source: GoalSource
  /** `categoryId|currency` of the budget a goal follows. */
  budget?: string
  account?: string
  currency?: string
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
  /** GO-15: "HH:mm". */
  reminderTimes?: string[]
  /** GO-18: typed as text, so "0,5" works too. */
  quickValues?: string[]
}

const ALL_DAYS = [0, 1, 2, 3, 4, 5, 6]
const TIME = /^([01]\d|2[0-3]):[0-5]\d$/
// Every half hour from 06:00 to 23:00; any other "HH:mm" can be typed.
const TIME_OPTIONS = Array.from({ length: 35 }, (_, i) => {
  const minutes = 360 + i * 30
  const value = `${String(Math.floor(minutes / 60)).padStart(2, '0')}:${minutes % 60 ? '30' : '00'}`
  return { value, label: value }
})
const toNumber = (v: string) => Number(v.replace(',', '.'))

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
  const source: GoalSource = Form.useWatch('source', form) ?? goal?.source ?? 'manual'
  const budgetKey = Form.useWatch('budget', form)
  const accountId = Form.useWatch('account', form)
  const pickedCurrency = Form.useWatch('currency', form)
  const { data: sources } = useGoalSources(open && !goal)
  const budget = sources?.budgets.find((b) => `${b.categoryId}|${b.currency}` === budgetKey)
  const linked = source !== 'manual'
  // The currency the amounts are in: the goal's, or the source being picked (G2).
  const currency = goal?.currency ?? (source === 'budget' ? budget?.currency : source === 'balance' ? sources?.accounts.find((a) => a.id === accountId)?.currency : source === 'contributions' ? pickedCurrency : undefined) ?? null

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
      reminderTimes: goal.reminderTimes, quickValues: goal.quickValues.map(String),
    })
  }, [open, goal, form, timeZone])

  /** GO-10: a source fixes the kind, the shape it allows, the rule and (a budget) the period. */
  function pickSource(next: GoalSource) {
    if (next === 'budget') form.setFieldsValue({ kind: 'quantity', shape: 'recurring', rule: 'at-most', period: 'month' })
    if (next === 'contributions') form.setFieldsValue({ kind: 'quantity', rule: 'at-least', period: 'month', currency: sources?.currencies[0] })
    if (next === 'balance') form.setFieldsValue({ kind: 'value', shape: 'deadline' })
  }

  async function handleSubmit(v: GoalFormValues) {
    const rec = v.shape === 'recurring'
    const src = goal?.source ?? v.source
    const [budgetCategory, budgetCurrency] = v.budget?.split('|') ?? []
    const color = !v.color ? null : (typeof v.color === 'string' ? v.color : v.color.toHexString()).slice(0, 7)
    const settings = {
      name: v.name.trim(),
      unit: src === 'manual' && (v.kind === 'quantity' || v.kind === 'value') ? v.unit?.trim() || null : null,
      color,
      icon: v.icon ?? null,
      weekdays: rec && v.period === 'day' && src === 'manual' ? v.weekdays.reduce((m, i) => m | (1 << i), 0) : EVERY_DAY,
      pace: v.pace,
      display: v.display,
      deadline: rec ? null : v.deadline!.format(DAY),
      // A budget goal's target is the budget's (GO-11); the 1 is ignored.
      target: dailyCheck || src === 'budget' ? 1 : v.target!,
      targetMax: rec && v.rule === 'between' ? v.targetMax! : null,
      reminderTimes: src === 'manual' ? [...(v.reminderTimes ?? [])].sort() : [],
      quickValues: src === 'manual' && hasShortcuts(v.kind) ? (v.quickValues ?? []).map(toNumber) : [],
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
          source: v.source,
          sourceRef: v.source === 'budget' ? budgetCategory : v.source === 'balance' ? v.account! : null,
          currency: v.source === 'budget' ? budgetCurrency : v.source === 'contributions' ? v.currency! : null,
        })
      message.success(t(goal ? 'goals.saved' : 'goals.created'))
      onClose()
    } catch (err) {
      message.error(toErrorMessage(err, t('goals.saveError')))
    }
  }

  const fixed = !!goal
  const noTarget = dailyCheck || source === 'budget'
  const valueSuffix = kind === 'duration' ? 'min' : kind === 'check' ? t('goals.form.days') : kind === 'scale' ? '/5' : unit || undefined
  const targetInput = <InputNumber className="!w-full" min={kind === 'scale' ? 1 : 0.0001} max={kind === 'scale' ? 5 : undefined} suffix={currency ?? valueSuffix} />
  const preview = f.sentence(
    { kind, rule: recurring ? rule : 'reach', period: recurring ? period : null, unit: unit ?? null, deadline: deadline?.format(DAY) ?? null, weekdays: linked ? EVERY_DAY : weekdays.reduce((m, i) => m | (1 << i), 0) || EVERY_DAY, currency },
    dailyCheck ? 1 : source === 'budget' ? (goal ? targetOn(goal, today.format(DAY))?.target ?? null : (budget?.amount ?? null)) : (target ?? null),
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
        initialValues={{ source: 'manual', kind: 'quantity', shape: 'recurring', rule: 'at-least', period: 'day', weekdays: ALL_DAYS, pace: true, display: 'ring' }}
      >
        <FormGroup title={t('goals.form.from_source')}>
          <Form.Item name="source" label={t('goals.form.source')} className="sm:col-span-2" extra={t(`goals.sourceHints.${source}`)}>
            <Segmented
              block
              disabled={fixed}
              onChange={(v) => pickSource(v as GoalSource)}
              options={GOAL_SOURCES.map((s) => ({
                value: s,
                label: t(`goals.sources.${s}`),
                disabled:
                  !fixed &&
                  ((s === 'budget' && !sources?.budgets.length) ||
                    (s === 'contributions' && !sources?.currencies.length) ||
                    (s === 'balance' && !sources?.accounts.length)),
              }))}
            />
          </Form.Item>
          {!fixed && source === 'budget' && (
            <Form.Item name="budget" label={t('goals.form.budget')} rules={[{ required: true, message: t('goals.form.sourceRequired') }]}>
              <Select
                options={sources?.budgets.map((b) => ({
                  value: `${b.categoryId}|${b.currency}`,
                  label: `${b.name} · ${f.amount({ kind: 'quantity', unit: null, currency: b.currency }, b.amount)}`,
                }))}
                onChange={(key: string) => !form.getFieldValue('name') && form.setFieldValue('name', sources?.budgets.find((b) => `${b.categoryId}|${b.currency}` === key)?.name)}
              />
            </Form.Item>
          )}
          {!fixed && source === 'contributions' && (
            <Form.Item name="currency" label={t('goals.form.currency')} rules={[{ required: true, message: t('goals.form.sourceRequired') }]}>
              <Select options={sources?.currencies.map((c) => ({ value: c, label: c }))} />
            </Form.Item>
          )}
          {!fixed && source === 'balance' && (
            <Form.Item name="account" label={t('goals.form.account')} rules={[{ required: true, message: t('goals.form.sourceRequired') }]}>
              <Select
                options={sources?.accounts.map((a) => ({ value: a.id, label: `${a.name} · ${a.currency}` }))}
                onChange={(id: string) => !form.getFieldValue('name') && form.setFieldValue('name', sources?.accounts.find((a) => a.id === id)?.name)}
              />
            </Form.Item>
          )}
        </FormGroup>

        <FormGroup title={t('goals.form.what')}>
          <Form.Item name="name" label={t('goals.form.name')} rules={[{ required: true, whitespace: true, message: t('goals.form.nameRequired') }]}>
            <Input maxLength={80} placeholder={t('goals.form.namePlaceholder')} autoFocus />
          </Form.Item>
          <Form.Item name="kind" label={t('goals.form.kind')} extra={t(`goals.kindHints.${kind}`)}>
            <Select
              disabled={fixed || linked}
              options={GOAL_KINDS.map((k) => ({ value: k, label: t(`goals.kinds.${k}`) }))}
              onChange={(k: GoalKind) => k === 'scale' && form.setFieldValue('shape', 'recurring')}
            />
          </Form.Item>
          {!linked && (kind === 'quantity' || kind === 'value') && (
            <Form.Item name="unit" label={t('goals.form.unit')}>
              <Input maxLength={20} placeholder={t('goals.form.unitPlaceholder')} />
            </Form.Item>
          )}
        </FormGroup>

        <FormGroup title={t('goals.form.rule')}>
          <Form.Item name="shape" label={t('goals.form.shape')}>
            <Segmented
              block
              disabled={fixed || source === 'budget' || source === 'balance'}
              options={[
                { value: 'recurring', label: t('goals.shapes.recurring') },
                { value: 'deadline', label: t('goals.shapes.deadline'), disabled: kind === 'scale' },
              ]}
            />
          </Form.Item>
          {recurring ? (
            <Form.Item name="period" label={t('goals.form.period')}>
              <Select disabled={fixed || source === 'budget'} options={GOAL_PERIODS.map((p) => ({ value: p, label: t(`goals.periods.${p}`) }))} />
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
                disabled={fixed || linked}
                options={(['at-least', 'at-most', 'between'] as const).map((r) => ({ value: r, label: t(`goals.rules.${r}`) }))}
              />
            </Form.Item>
          )}
          {!noTarget && (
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
          {recurring && period === 'day' && !linked && (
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

        {!linked && (
          <FormGroup title={t('goals.form.remind')}>
            <Form.Item
              name="reminderTimes"
              label={t('goals.form.reminderTimes')}
              extra={t('goals.form.reminderTimesExtra')}
              rules={[{ validator: (_, v?: string[]) => (!v || v.every((x) => TIME.test(x)) ? Promise.resolve() : Promise.reject(new Error(t('goals.form.reminderTimesInvalid')))) }]}
            >
              <Select mode="tags" maxCount={24} options={TIME_OPTIONS} placeholder={t('goals.form.reminderTimesPlaceholder')} tokenSeparators={[' ', ',']} />
            </Form.Item>
            {hasShortcuts(kind) && (
              <Form.Item
                name="quickValues"
                label={t('goals.form.quickValues')}
                extra={t('goals.form.quickValuesExtra')}
                rules={[{ validator: (_, v?: string[]) => (!v || v.every((x) => toNumber(x) > 0) ? Promise.resolve() : Promise.reject(new Error(t('goals.form.quickValuesInvalid')))) }]}
              >
                <Select mode="tags" maxCount={3} open={false} suffixIcon={valueSuffix} placeholder={t('goals.form.quickValuesPlaceholder')} tokenSeparators={[' ', ';']} />
              </Form.Item>
            )}
          </FormGroup>
        )}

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
