import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Form, InputNumber, Modal, Typography } from 'antd'
import type { Dayjs } from 'dayjs'
import { toErrorMessage } from '@/lib/api/envelope'
import { CategorySelect, type CategorySelection } from '../../components/CategorySelect'
import { useSetBudget } from '../../hooks/useBudgets'
import { useCategoryNames } from '../../hooks/useCategories'
import type { BudgetStatusDto } from '../../models'

interface BudgetFormValues {
  category?: CategorySelection
  amount: number
}

/** New budget, or a new value for one: either way it holds from the month on screen (OR-6). */
export function BudgetFormModal({
  open,
  budget,
  currency,
  month,
  onClose,
}: {
  open: boolean
  budget: BudgetStatusDto | null
  currency: string
  month: Dayjs
  onClose: () => void
}) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const names = useCategoryNames()
  const [form] = Form.useForm<BudgetFormValues>()
  const setBudget = useSetBudget()

  useEffect(() => {
    if (!open) return
    form.resetFields()
    if (budget) form.setFieldsValue({ amount: budget.amount })
  }, [open, budget, form])

  async function handleSubmit(values: BudgetFormValues) {
    const categoryId = budget?.categoryId ?? values.category?.systemCategoryId ?? values.category?.userCategoryId
    if (!categoryId) return
    try {
      await setBudget.mutateAsync({ categoryId, currency, month: month.format('YYYY-MM-DD'), amount: values.amount })
      message.success(t('finances.budgets.saved'))
      onClose()
    } catch (err) {
      message.error(toErrorMessage(err, t('finances.budgets.saveError')))
    }
  }

  return (
    <Modal
      open={open}
      title={budget ? t('finances.budgets.editTitle') : t('finances.budgets.newTitle')}
      onCancel={onClose}
      onOk={() => form.submit()}
      okButtonProps={{ loading: setBudget.isPending }}
      okText={t('common.save')}
      cancelText={t('common.cancel')}
      destroyOnHidden
    >
      <Form form={form} layout="vertical" onFinish={handleSubmit}>
        {budget ? (
          <Form.Item label={t('finances.budgets.category')}>
            <Typography.Text strong>{names.get(budget.categoryId) ?? '—'}</Typography.Text>
          </Form.Item>
        ) : (
          <Form.Item
            name="category"
            label={t('finances.budgets.category')}
            rules={[
              {
                validator: (_, v?: CategorySelection) =>
                  v?.systemCategoryId || v?.userCategoryId
                    ? Promise.resolve()
                    : Promise.reject(new Error(t('finances.budgets.categoryRequired'))),
              },
            ]}
          >
            <CategorySelect nature="expense" />
          </Form.Item>
        )}
        <Form.Item
          name="amount"
          label={t('finances.budgets.amount')}
          extra={t('finances.budgets.startsHelp', { month: month.format('MM/YYYY') })}
          rules={[{ required: true, message: t('finances.budgets.amountRequired') }]}
        >
          <InputNumber style={{ width: '100%' }} min={0.01} step={10} prefix={currency} />
        </Form.Item>
      </Form>
    </Modal>
  )
}
