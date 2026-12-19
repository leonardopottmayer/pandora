import { useEffect, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Form, Modal } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'

interface RecordFormModalProps<V> {
  open: boolean
  title: string
  /** Set when the modal opens: the record's values when editing, the defaults when creating. */
  initialValues: Partial<V>
  onSubmit: (values: V) => Promise<unknown>
  onClose: () => void
  pending: boolean
  saved: string
  width?: number
  children: ReactNode
}

/** The Career form modals' shared frame: fills the form on open, saves, reports and closes. */
export function RecordFormModal<V extends object>({ open, title, initialValues, onSubmit, onClose, pending, saved, width, children }: RecordFormModalProps<V>) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const [form] = Form.useForm<V>()

  useEffect(() => {
    if (!open) return
    form.resetFields()
    form.setFieldsValue(initialValues as Parameters<typeof form.setFieldsValue>[0])
    // Only on open: the values must not reset while the user types.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open])

  async function handleFinish(values: V) {
    try {
      await onSubmit(values)
      message.success(saved)
      onClose()
    } catch (err) {
      message.error(toErrorMessage(err, t('career.saveError')))
    }
  }

  return (
    <Modal
      open={open}
      title={title}
      width={width}
      onCancel={onClose}
      onOk={() => form.submit()}
      okButtonProps={{ loading: pending }}
      okText={t('common.save')}
      cancelText={t('common.cancel')}
      destroyOnHidden
      styles={{ body: { maxHeight: 'calc(100dvh - 260px)', overflowY: 'auto', paddingRight: 8 } }}
    >
      <Form form={form} layout="vertical" onFinish={handleFinish}>
        {children}
      </Form>
    </Modal>
  )
}
