import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { Form, Input, Modal } from 'antd'

interface Props {
  open: boolean
  title: string
  initialName?: string
  saving: boolean
  onSubmit: (name: string) => void
  onClose: () => void
}

/** The board's name, for a new board and for renaming one. */
export function BoardNameModal({ open, title, initialName = '', saving, onSubmit, onClose }: Props) {
  const { t } = useTranslation()
  const [form] = Form.useForm<{ name: string }>()

  useEffect(() => {
    if (open) form.setFieldsValue({ name: initialName })
  }, [open, initialName, form])

  return (
    <Modal
      open={open}
      title={title}
      okText={t('common.save')}
      cancelText={t('common.cancel')}
      confirmLoading={saving}
      onOk={() => form.submit()}
      onCancel={onClose}
      destroyOnHidden
    >
      <Form form={form} layout="vertical" onFinish={({ name }) => onSubmit(name.trim())}>
        <Form.Item
          name="name"
          label={t('whiteboards.boards.name')}
          rules={[{ required: true, whitespace: true, message: t('whiteboards.boards.nameRequired') }, { max: 100 }]}
        >
          <Input autoFocus maxLength={100} />
        </Form.Item>
      </Form>
    </Modal>
  )
}
