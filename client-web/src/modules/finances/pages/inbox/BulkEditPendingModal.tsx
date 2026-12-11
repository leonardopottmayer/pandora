import { useTranslation } from 'react-i18next'
import { App, Form, Input, Modal, Typography } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import type { PendingTransactionDto } from '../../models'
import { CategorySelect, type CategorySelection } from '../../components/CategorySelect'
import { useBulkUpdatePendingTransactions } from '../../hooks/usePendingTransactions'
import { natureForKind } from '../../lib/enums'

interface BulkEditValues {
  category?: CategorySelection
  payee?: string
  description?: string
  notes?: string
}

interface BulkEditPendingModalProps {
  pendings: PendingTransactionDto[]
  onClose: () => void
  onDone: () => void
}

/** Applies the same fields to every selected suggestion; blank fields are left as they are. */
export function BulkEditPendingModal({ pendings, onClose, onDone }: BulkEditPendingModalProps) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const [form] = Form.useForm<BulkEditValues>()
  const mutation = useBulkUpdatePendingTransactions()

  // Categories are filtered by nature only when every selected suggestion shares it.
  const natures = new Set(pendings.map((p) => natureForKind(p.kind)))
  const nature = natures.size === 1 ? [...natures][0] : undefined

  async function handleSave() {
    const values = form.getFieldsValue()
    const body = {
      ids: pendings.map((p) => p.id),
      systemCategoryId: values.category?.systemCategoryId ?? null,
      userCategoryId: values.category?.userCategoryId ?? null,
      payee: values.payee?.trim() || null,
      description: values.description?.trim() || null,
      notes: values.notes?.trim() || null,
    }
    if (!body.systemCategoryId && !body.userCategoryId && !body.payee && !body.description && !body.notes) {
      message.warning(t('finances.inbox.bulkEditEmpty'))
      return
    }
    try {
      await mutation.mutateAsync(body)
      message.success(t('finances.inbox.bulkEdited', { count: pendings.length }))
      onDone()
    } catch (err) {
      message.error(toErrorMessage(err, t('finances.inbox.bulkEditError')))
    }
  }

  return (
    <Modal
      open
      title={t('finances.inbox.bulkEditTitle', { count: pendings.length })}
      onCancel={onClose}
      onOk={handleSave}
      okText={t('common.save')}
      cancelText={t('common.cancel')}
      okButtonProps={{ loading: mutation.isPending }}
      destroyOnHidden
    >
      <Typography.Paragraph type="secondary">{t('finances.inbox.bulkEditHint')}</Typography.Paragraph>
      <Form form={form} layout="vertical">
        <Form.Item name="category" label={t('finances.transactions.category')}>
          <CategorySelect nature={nature} />
        </Form.Item>
        <Form.Item name="payee" label={t('finances.transactions.payee')}>
          <Input maxLength={200} />
        </Form.Item>
        <Form.Item name="description" label={t('finances.transactions.description')}>
          <Input maxLength={500} />
        </Form.Item>
        <Form.Item name="notes" label={t('finances.transactions.notes')}>
          <Input.TextArea rows={2} maxLength={2000} />
        </Form.Item>
      </Form>
    </Modal>
  )
}
