import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router-dom'
import { App, Form, Input, Modal } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import { useCreateRadar } from '../hooks/useRadar'

/** A new radar needs only its name; the rest has defaults and lives in its settings. */
export function RadarFormModal({ open, onClose }: { open: boolean; onClose: () => void }) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const navigate = useNavigate()
  const [form] = Form.useForm<{ name: string }>()
  const create = useCreateRadar()

  useEffect(() => {
    if (open) form.resetFields()
  }, [open, form])

  async function submit({ name }: { name: string }) {
    try {
      const radar = await create.mutateAsync({ name: name.trim() })
      message.success(t('radar.created'))
      onClose()
      navigate(`/radar/${radar.id}/sources`)
    } catch (err) {
      message.error(toErrorMessage(err, t('radar.saveError')))
    }
  }

  return (
    <Modal
      open={open}
      title={t('radar.newTitle')}
      width={520}
      okText={t('radar.create')}
      cancelText={t('common.cancel')}
      confirmLoading={create.isPending}
      onOk={() => form.submit()}
      onCancel={onClose}
      destroyOnHidden
    >
      <Form form={form} layout="vertical" onFinish={submit} requiredMark={false}>
        <Form.Item name="name" label={t('radar.form.name')} rules={[{ required: true, whitespace: true, max: 60 }]} extra={t('radar.form.nameHint')}>
          <Input autoFocus maxLength={60} />
        </Form.Item>
      </Form>
    </Modal>
  )
}
