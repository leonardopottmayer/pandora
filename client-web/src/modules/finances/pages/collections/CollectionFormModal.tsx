import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Button, ColorPicker, Form, Input, Modal, Tag, Typography } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import type { CollectionDto } from '../../models'
import { useCreateCollection, useUpdateCollection } from '../../hooks/useCollections'
import { TagLabel } from '../tags/TagLabel'

interface CollectionFormModalProps {
  open: boolean
  collection?: CollectionDto | null
  onClose: () => void
  /** Hands over the one just created. */
  onCreated?: (collection: CollectionDto) => void
}

interface CollectionFormValues {
  name: string
  color?: string | null
}

export function CollectionFormModal({ open, collection, onClose, onCreated }: CollectionFormModalProps) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const [form] = Form.useForm<CollectionFormValues>()
  const isEdit = !!collection
  const name = Form.useWatch('name', form)
  const color = Form.useWatch('color', form)

  const createMutation = useCreateCollection()
  const updateMutation = useUpdateCollection()
  const pending = createMutation.isPending || updateMutation.isPending

  useEffect(() => {
    if (!open) return
    if (collection) form.setFieldsValue({ name: collection.name, color: collection.color })
    else form.resetFields()
  }, [open, collection, form])

  async function handleSubmit(values: CollectionFormValues) {
    const body = { name: values.name, color: values.color ?? null }
    try {
      if (collection) {
        await updateMutation.mutateAsync({ id: collection.id, body })
        message.success(t('finances.collections.updated'))
      } else {
        const created = await createMutation.mutateAsync(body)
        message.success(t('finances.collections.created'))
        onCreated?.(created)
      }
      onClose()
    } catch (err) {
      message.error(toErrorMessage(err, t('finances.collections.saveError')))
    }
  }

  return (
    <Modal
      open={open}
      title={isEdit ? t('finances.collections.editTitle') : t('finances.collections.newTitle')}
      onCancel={onClose}
      onOk={() => form.submit()}
      okButtonProps={{ loading: pending }}
      okText={t('common.save')}
      cancelText={t('common.cancel')}
      destroyOnHidden
      styles={{ body: { maxHeight: 'calc(100dvh - 260px)', overflowY: 'auto', paddingRight: 8 } }}
    >
      <Form form={form} layout="vertical" initialValues={{ color: null }} onFinish={handleSubmit}>
        <Form.Item
          name="name"
          label={t('finances.collections.name')}
          rules={[{ required: true, message: t('finances.collections.nameRequired') }]}
        >
          <Input maxLength={100} />
        </Form.Item>
        <Form.Item label={t('finances.tags.color')} extra={t('finances.tags.colorHelp')}>
          <div className="flex flex-wrap items-center gap-2">
            <Form.Item name="color" noStyle getValueFromEvent={(_, hex: string) => hex}>
              <ColorPicker format="hex">
                <Button>{t('finances.tags.chooseColor')}</Button>
              </ColorPicker>
            </Form.Item>
            <Button type="link" disabled={!color} onClick={() => form.setFieldValue('color', null)}>{t('finances.tags.clearColor')}</Button>
          </div>
        </Form.Item>
        <div className="flex min-w-0 flex-col items-start gap-2">
          <Typography.Text type="secondary" className="text-xs">{t('finances.tags.preview')}</Typography.Text>
          <Tag className="max-w-full"><TagLabel name={name?.trim() || t('finances.collections.previewName')} color={color} /></Tag>
        </div>
      </Form>
    </Modal>
  )
}
