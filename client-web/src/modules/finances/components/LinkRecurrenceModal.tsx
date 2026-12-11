import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Modal, Select, Typography } from 'antd'
import dayjs from 'dayjs'
import { toErrorMessage } from '@/lib/api/envelope'
import type { TransactionDto } from '../models'
import { useRecurringTransactions } from '../hooks/useRecurringTransactions'
import { useLinkTransactionToRecurrence } from '../hooks/useTransactions'
import { formatDate, formatMoney } from '../lib/format'

interface LinkRecurrenceModalProps {
  transaction: TransactionDto
  onClose: () => void
}

/**
 * Marks a transaction the user already has as a recurrence's occurrence for its period, so the
 * recurrence does not produce it again. Recurrences on the same card or account come first,
 * nearest scheduled date first.
 */
export function LinkRecurrenceModal({ transaction, onClose }: LinkRecurrenceModalProps) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const [recurringId, setRecurringId] = useState<string>()
  const { data: recurrences, isLoading } = useRecurringTransactions()
  const mutation = useLinkTransactionToRecurrence()

  const sameTarget = (cardId: string | null, accountId: string | null) =>
    transaction.cardId ? cardId === transaction.cardId : accountId === transaction.accountId
  const distance = (date: string) => Math.abs(dayjs(date).diff(dayjs(transaction.occurredOn), 'day'))

  const options = (recurrences ?? [])
    .filter((r) => r.status !== 'finished')
    .sort((a, b) =>
      Number(sameTarget(b.cardId, b.accountId)) - Number(sameTarget(a.cardId, a.accountId))
      || distance(a.nextOccurrenceOn) - distance(b.nextOccurrenceOn))
    .map((r) => ({
      value: r.id,
      label: [
        r.name,
        r.amount != null ? formatMoney(r.amount, transaction.currency) : null,
        t('finances.recurring.linkNext', { date: formatDate(r.nextOccurrenceOn) }),
      ].filter(Boolean).join(' · '),
    }))

  async function handleLink() {
    if (!recurringId) return
    try {
      const result = await mutation.mutateAsync({ id: transaction.id, recurringTransactionId: recurringId })
      message.success(
        result.resolvedPendingId
          ? t('finances.recurring.linkedResolved')
          : result.skippedOccurrenceOn
            ? t('finances.recurring.linkedSkipped', { date: formatDate(result.skippedOccurrenceOn) })
            : t('finances.recurring.linked'),
      )
      onClose()
    } catch (err) {
      message.error(toErrorMessage(err, t('finances.recurring.linkError')))
    }
  }

  return (
    <Modal
      open
      title={t('finances.recurring.linkTitle')}
      onCancel={onClose}
      onOk={handleLink}
      okButtonProps={{ disabled: !recurringId, loading: mutation.isPending }}
      okText={t('finances.recurring.link')}
      cancelText={t('common.cancel')}
      destroyOnHidden
    >
      <div className="flex flex-col gap-3">
        <Typography.Text className="truncate" title={transaction.description}>
          {transaction.description} · {formatDate(transaction.occurredOn)}
        </Typography.Text>
        <Select
          showSearch
          optionFilterProp="label"
          aria-label={t('finances.recurring.linkTarget')}
          placeholder={t('finances.recurring.linkTarget')}
          loading={isLoading}
          options={options}
          value={recurringId}
          onChange={setRecurringId}
        />
        <Typography.Text type="secondary" className="text-xs">{t('finances.recurring.linkHint')}</Typography.Text>
      </div>
    </Modal>
  )
}
