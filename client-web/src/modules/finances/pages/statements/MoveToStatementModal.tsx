import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Modal, Select, Typography } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import type { TransactionDto } from '../../models'
import { STATEMENT_STATUS_META } from '../../lib/enums'
import { formatReferenceMonth } from '../../lib/format'
import { useCardStatements } from '../../hooks/useCards'
import { useMoveTransactionToStatement } from '../../hooks/useTransactions'

interface MoveToStatementModalProps {
  transaction: TransactionDto
  cardId: string
  onClose: () => void
}

/** Moves a card purchase to another statement of the same card, closed ones included. */
export function MoveToStatementModal({ transaction, cardId, onClose }: MoveToStatementModalProps) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const [statementId, setStatementId] = useState<string>()
  const { data: statements, isLoading } = useCardStatements(cardId)
  const moveMutation = useMoveTransactionToStatement()

  const options = (statements ?? [])
    .filter((s) => s.id !== transaction.cardStatementId)
    .sort((a, b) => b.referenceMonth.localeCompare(a.referenceMonth))
    .map((s) => ({
      value: s.id,
      label: `${formatReferenceMonth(s.referenceMonth)} · ${t(STATEMENT_STATUS_META[s.status].labelKey)}`,
    }))

  async function handleMove() {
    if (!statementId) return
    try {
      await moveMutation.mutateAsync({ id: transaction.id, statementId })
      message.success(t('finances.statements.moved'))
      onClose()
    } catch (err) {
      message.error(toErrorMessage(err, t('finances.statements.moveError')))
    }
  }

  return (
    <Modal
      open
      title={t('finances.statements.moveTitle')}
      onCancel={onClose}
      onOk={handleMove}
      okButtonProps={{ disabled: !statementId, loading: moveMutation.isPending }}
      okText={t('finances.statements.move')}
      cancelText={t('common.cancel')}
      destroyOnHidden
    >
      <div className="flex flex-col gap-3">
        <Typography.Text className="truncate" title={transaction.description}>{transaction.description}</Typography.Text>
        <Select
          aria-label={t('finances.statements.moveTarget')}
          placeholder={t('finances.statements.moveTarget')}
          loading={isLoading}
          options={options}
          value={statementId}
          onChange={setStatementId}
        />
        <Typography.Text type="secondary" className="text-xs">{t('finances.statements.moveHint')}</Typography.Text>
      </div>
    </Modal>
  )
}
