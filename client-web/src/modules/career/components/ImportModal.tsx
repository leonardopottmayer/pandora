import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Alert, App, Form, Input, Modal, Segmented, Upload } from 'antd'
import type { UploadFile } from 'antd'
import { CloudUploadOutlined } from '@ant-design/icons'
import { toErrorMessage } from '@/lib/api/envelope'
import { useImportFile, useImportText } from '../hooks/useCareer'

interface Values {
  files?: UploadFile[]
  text?: string
}

/** Sends a resume (PDF or image) or a pasted profile text to be read by AI into drafts; the bell follows the reading. */
export function ImportModal({ open, onClose }: { open: boolean; onClose: () => void }) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const [form] = Form.useForm<Values>()
  const [source, setSource] = useState<'file' | 'text'>('file')
  const fromFile = useImportFile()
  const fromText = useImportText()
  const pending = fromFile.isPending || fromText.isPending

  async function submit(values: Values) {
    try {
      if (source === 'file') await fromFile.mutateAsync(values.files![0].originFileObj!)
      else await fromText.mutateAsync(values.text!.trim())
      message.success(t('career.inbox.importSent'))
      form.resetFields()
      onClose()
    } catch (err) {
      message.error(toErrorMessage(err, t('career.inbox.importError')))
    }
  }

  return (
    <Modal
      open={open}
      title={t('career.inbox.importTitle')}
      onCancel={onClose}
      onOk={() => form.submit()}
      okText={t('career.inbox.importSend')}
      cancelText={t('common.cancel')}
      okButtonProps={{ loading: pending }}
      destroyOnHidden
      styles={{ body: { maxHeight: 'calc(100dvh - 260px)', overflowY: 'auto', paddingRight: 8 } }}
    >
      <Form form={form} layout="vertical" onFinish={submit} initialValues={{ files: [] }}>
        <Segmented
          block
          className="mb-4"
          value={source}
          onChange={(v) => setSource(v as 'file' | 'text')}
          options={[{ value: 'file', label: t('career.inbox.sourceFile') }, { value: 'text', label: t('career.inbox.sourceText') }]}
        />
        {source === 'file' ? (
          <Form.Item name="files" valuePropName="fileList" getValueFromEvent={(e: { fileList: UploadFile[] }) => e.fileList}
            rules={[{ required: true, type: 'array', min: 1, message: t('career.inbox.chooseFile') }]}>
            <Upload.Dragger accept=".pdf,image/*" maxCount={1} beforeUpload={() => false} disabled={pending}>
              <p className="ant-upload-drag-icon"><CloudUploadOutlined /></p>
              <p className="ant-upload-text">{t('career.inbox.dropFile')}</p>
              <p className="ant-upload-hint">{t('career.inbox.fileHint')}</p>
            </Upload.Dragger>
          </Form.Item>
        ) : (
          <Form.Item name="text" extra={t('career.inbox.textHint')}
            rules={[{ required: true, whitespace: true, message: t('career.inbox.textRequired') }]}>
            <Input.TextArea rows={10} maxLength={100_000} placeholder={t('career.inbox.textPlaceholder')} />
          </Form.Item>
        )}
        <Alert type="info" showIcon title={t('career.inbox.aiNotice')} />
      </Form>
    </Modal>
  )
}
