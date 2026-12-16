import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { App, DatePicker, Form, Input, InputNumber, Modal, Select } from 'antd'
import dayjs, { type Dayjs } from 'dayjs'
import { toErrorMessage } from '@/lib/api/envelope'
import { type PendingTransactionDto, type TransactionKind } from '../../models'
import { natureForKind, transactionKindLabelKey } from '../../lib/enums'
import { CategorySelect, type CategorySelection } from '../../components/CategorySelect'
import { useUpdatePendingTransaction } from '../../hooks/usePendingTransactions'
import { useAccounts } from '../../hooks/useAccounts'
import { useCards } from '../../hooks/useCards'

const ACCOUNT_KINDS: TransactionKind[] = [
  'income',
  'expense',
  'adjustment',
  'yield',
  'investment-contribution',
  'investment-redemption',
]
const CARD_KINDS: TransactionKind[] = ['expense', 'refund']


interface PendingFormValues {
  kind: TransactionKind
  amount: number
  occurredOn: Dayjs
  description: string
  payee?: string
  notes?: string
  category?: CategorySelection
  /** `account:<id>` or `card:<id>`; only for a suggestion with no target yet (a receipt read by AI). */
  target?: string
}

interface PendingTransactionEditModalProps {
  open: boolean
  pending?: PendingTransactionDto | null
  onClose: () => void
}

export function PendingTransactionEditModal({
  open,
  pending,
  onClose,
}: PendingTransactionEditModalProps) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const [form] = Form.useForm<PendingFormValues>()
  const kind = Form.useWatch('kind', form)
  const target = Form.useWatch('target', form)
  const updateMutation = useUpdatePendingTransaction()
  const needsTarget = !!pending && !pending.accountId && !pending.cardId
  const { data: accounts } = useAccounts()
  const { data: cards } = useCards()

  const isCard = !!pending?.cardId || !!target?.startsWith('card:')
  const kindOptions = (isCard ? CARD_KINDS : ACCOUNT_KINDS).map((k) => ({
    value: k,
    label: t(transactionKindLabelKey(k)),
  }))

  useEffect(() => {
    if (!open || !pending) return
    form.setFieldsValue({
      kind: pending.kind,
      amount: pending.amount ?? undefined,
      occurredOn: dayjs(pending.occurredOn),
      description: pending.description,
      payee: pending.payee ?? undefined,
      notes: pending.notes ?? undefined,
      category: {
        systemCategoryId: pending.systemCategoryId,
        userCategoryId: pending.userCategoryId,
      },
    })
  }, [open, pending, form])

  async function handleSubmit(values: PendingFormValues) {
    if (!pending) return
    const [targetKind, targetId] = values.target?.split(':') ?? []
    try {
      await updateMutation.mutateAsync({
        id: pending.id,
        body: {
          kind: values.kind,
          amount: values.amount ?? null,
          occurredOn: values.occurredOn.format('YYYY-MM-DD'),
          description: values.description,
          payee: values.payee ?? null,
          notes: values.notes ?? null,
          systemCategoryId: values.category?.systemCategoryId ?? null,
          userCategoryId: values.category?.userCategoryId ?? null,
          // Preserve the statement hint generated for card-targeted proposals.
          suggestedStatementId: pending.suggestedStatementId,
          ...(targetKind === 'account' && { accountId: targetId }),
          ...(targetKind === 'card' && { cardId: targetId }),
        },
      })
      message.success(t('finances.inbox.updated'))
      onClose()
    } catch (err) {
      message.error(toErrorMessage(err, t('finances.inbox.saveError')))
    }
  }

  return (
    <Modal
      open={open}
      title={t('finances.inbox.editTitle')}
      onCancel={onClose}
      onOk={() => form.submit()}
      okButtonProps={{ loading: updateMutation.isPending }}
      okText={t('common.save')}
      cancelText={t('common.cancel')}
      destroyOnHidden
      width={640}
    >
      <Form form={form} layout="vertical" onFinish={handleSubmit}>
        {needsTarget && (
          <Form.Item
            name="target"
            label={t('finances.inbox.target')}
            extra={t('finances.inbox.targetHint')}
          >
            <Select
              showSearch
              optionFilterProp="label"
              options={[
                {
                  label: t('nav.accounts'),
                  options: (accounts ?? []).filter((a) => !a.archivedAt).map((a) => ({ value: `account:${a.id}`, label: a.name })),
                },
                {
                  label: t('nav.cards'),
                  options: (cards ?? []).filter((c) => !c.archivedAt).map((c) => ({ value: `card:${c.id}`, label: c.name })),
                },
              ]}
            />
          </Form.Item>
        )}
        <Form.Item
          name="description"
          label={t('finances.transactions.description')}
          rules={[{ required: true, message: t('finances.transactions.descriptionRequired') }]}
        >
          <Input maxLength={200} />
        </Form.Item>

        <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
          <Form.Item
            name="amount"
            label={t('finances.transactions.amount')}
            rules={[{ required: true, message: t('finances.transactions.amountRequired') }]}
          >
            <InputNumber style={{ width: '100%' }} min={0.01} step={0.01} prefix={pending?.currency} />
          </Form.Item>

          <Form.Item
            name="occurredOn"
            label={t('finances.transactions.occurredOn')}
            rules={[{ required: true, message: t('finances.transactions.occurredOnRequired') }]}
          >
            <DatePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
          </Form.Item>

          <Form.Item name="kind" label={t('finances.transactions.kind')} rules={[{ required: true }]}>
            <Select options={kindOptions} />
          </Form.Item>

          <Form.Item name="category" label={t('finances.transactions.category')}>
            <CategorySelect nature={kind ? natureForKind(kind) : undefined} />
          </Form.Item>
        </div>

        <details open={!!(pending?.payee || pending?.notes) || undefined}>
          <summary className="mb-3 w-fit cursor-pointer select-none text-sm">
            {t('finances.transactions.moreOptions')}
          </summary>
          <Form.Item name="payee" label={t('finances.transactions.payee')}>
            <Input maxLength={120} />
          </Form.Item>

          <Form.Item name="notes" label={t('finances.transactions.notes')}>
            <Input.TextArea rows={2} maxLength={500} />
          </Form.Item>
        </details>
      </Form>
    </Modal>
  )
}
