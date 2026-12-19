import { useTranslation } from 'react-i18next'
import type { Dayjs } from 'dayjs'
import { Form, Input, InputNumber, Select } from 'antd'
import { SALARY_PERIODS, type SalaryDto, type SalaryPeriod } from '../models'
import * as service from '../services/career.service'
import { useCareerWrites } from '../hooks/useCareer'
import { RecordFormModal } from './RecordFormModal'
import { DateField } from './fields'
import { fromApiDate, optional, toApiDate } from '../lib/forms'

interface Values {
  effectiveFrom: Dayjs
  amount: number
  currency: string
  period: SalaryPeriod
  benefits?: string
  note?: string
}

/** One value of a position's salary history; a new one starts from the last value's currency and period. */
export function SalaryFormModal({ open, positionId, salary, last, onClose }: {
  open: boolean
  positionId: string
  salary: SalaryDto | null
  last?: SalaryDto
  onClose: () => void
}) {
  const { t } = useTranslation()
  const { save } = useCareerWrites(service.salaries)
  return (
    <RecordFormModal<Values>
      open={open}
      title={t(salary ? 'career.salaries.editTitle' : 'career.salaries.newTitle')}
      initialValues={salary
        ? { ...salary, effectiveFrom: fromApiDate(salary.effectiveFrom), benefits: salary.benefits ?? undefined, note: salary.note ?? undefined }
        : { currency: last?.currency ?? 'BRL', period: last?.period ?? 'monthly' }}
      onSubmit={(v) => {
        const body = { effectiveFrom: toApiDate(v.effectiveFrom)!, amount: v.amount, currency: v.currency.trim().toUpperCase(), period: v.period, benefits: optional(v.benefits), note: optional(v.note) }
        return save.mutateAsync({ id: salary?.id, body: salary ? body : { ...body, positionId } })
      }}
      onClose={onClose}
      pending={save.isPending}
      saved={t('career.saved')}
    >
      <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
        <DateField name="effectiveFrom" label={t('career.salaries.effectiveFrom')} required message={t('career.startRequired')} />
        <Form.Item name="amount" label={t('career.salaries.amount')} rules={[{ required: true, message: t('career.salaries.amountRequired') }]}>
          <InputNumber className="w-full" min={0} precision={2} decimalSeparator=","/>
        </Form.Item>
        <Form.Item name="currency" label={t('career.salaries.currency')} rules={[{ required: true, pattern: /^[A-Za-z]{3}$/, message: t('career.salaries.currencyInvalid') }]}>
          <Input maxLength={3} className="uppercase" />
        </Form.Item>
        <Form.Item name="period" label={t('career.salaries.period')} rules={[{ required: true }]}>
          <Select options={SALARY_PERIODS.map((x) => ({ value: x, label: t(`career.salaryPeriods.${x}`) }))} />
        </Form.Item>
      </div>
      <Form.Item name="benefits" label={t('career.salaries.benefits')}>
        <Input.TextArea maxLength={1000} autoSize={{ minRows: 2, maxRows: 5 }} />
      </Form.Item>
      <Form.Item name="note" label={t('career.salaries.note')}>
        <Input.TextArea maxLength={1000} autoSize={{ minRows: 2, maxRows: 5 }} />
      </Form.Item>
    </RecordFormModal>
  )
}
