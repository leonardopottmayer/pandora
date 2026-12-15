import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Button, Empty, Popconfirm, Spin, Typography, Upload } from 'antd'
import { DeleteOutlined, FolderOpenOutlined, PaperClipOutlined, UploadOutlined } from '@ant-design/icons'
import { toErrorMessage } from '@/lib/api/envelope'
import { LibraryFilePicker } from '@/components/library/LibraryFilePicker'
import { useAttachFromLibrary, useAttachments, useDeleteAttachment, useUploadAttachment } from '../hooks/useProjects'
import { openAttachment } from '../services/projects.service'

const MAX_BYTES = 25 * 1024 * 1024

const size = (bytes: number) =>
  bytes < 1024 * 1024 ? `${Math.max(1, Math.round(bytes / 1024))} KB` : `${(bytes / (1024 * 1024)).toFixed(1)} MB`

/** The item's files: add any file up to 25 MB or one from the library, open, remove (the file stays in the library). */
export function ItemAttachmentsTab({ itemKey, readOnly }: { itemKey: string; readOnly: boolean }) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const { data, isLoading } = useAttachments(itemKey)
  const upload = useUploadAttachment()
  const remove = useDeleteAttachment()
  const attach = useAttachFromLibrary()
  const [picking, setPicking] = useState(false)

  async function handleUpload(file: File) {
    if (file.size > MAX_BYTES) {
      message.error(t('projects.attachments.tooLarge', { name: file.name }))
      return
    }
    try {
      await upload.mutateAsync({ key: itemKey, file })
      message.success(t('projects.attachments.uploaded', { name: file.name }))
    } catch (err) {
      message.error(toErrorMessage(err, t('projects.attachments.uploadError')))
    }
  }

  async function handlePick(libraryFileId: string, name: string) {
    try {
      await attach.mutateAsync({ key: itemKey, libraryFileId })
      message.success(t('projects.attachments.uploaded', { name }))
      setPicking(false)
    } catch (err) {
      message.error(toErrorMessage(err, t('projects.attachments.uploadError')))
    }
  }

  async function run(action: Promise<unknown>, fallback: string) {
    try {
      await action
    } catch (err) {
      message.error(toErrorMessage(err, fallback))
    }
  }

  return (
    <div className="flex flex-col gap-3">
      {!readOnly && (
        <div className="flex flex-wrap gap-2">
          <Upload multiple showUploadList={false} beforeUpload={(file) => (void handleUpload(file), false)}>
            <Button icon={<UploadOutlined />} loading={upload.isPending}>
              {t('projects.attachments.upload')}
            </Button>
          </Upload>
          <Button icon={<FolderOpenOutlined />} onClick={() => setPicking(true)}>
            {t('projects.attachments.fromLibrary')}
          </Button>
          <LibraryFilePicker
            open={picking}
            title={t('projects.attachments.pickTitle')}
            uploadLabel={t('projects.attachments.uploadAndAttach')}
            onUpload={async (file) => {
              await handleUpload(file)
              setPicking(false)
            }}
            onPick={(file) => void handlePick(file.id, file.name)}
            onClose={() => setPicking(false)}
          />
        </div>
      )}
      {isLoading ? (
        <Spin size="small" />
      ) : !data?.length ? (
        <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={t('projects.attachments.empty')} />
      ) : (
        data.map((a) => (
          <div key={a.id} className="flex items-center justify-between gap-2">
            <span className="flex min-w-0 flex-1 items-center gap-2">
              <PaperClipOutlined />
              <Typography.Link ellipsis title={a.fileName} onClick={() => void run(openAttachment(itemKey, a.id), t('projects.attachments.openError'))}>
                {a.fileName}
              </Typography.Link>
            </span>
            <Typography.Text type="secondary" className="shrink-0 whitespace-nowrap tabular-nums">{size(a.sizeBytes)}</Typography.Text>
            {!readOnly && (
              <Popconfirm
                title={t('projects.attachments.deleteConfirm')}
                okText={t('common.delete')}
                cancelText={t('common.cancel')}
                onConfirm={() => run(remove.mutateAsync({ key: itemKey, id: a.id }), t('projects.attachments.deleteError'))}
              >
                <Button size="small" type="text" danger icon={<DeleteOutlined />} aria-label={t('projects.attachments.deleteNamed', { name: a.fileName })} />
              </Popconfirm>
            )}
          </div>
        ))
      )}
    </div>
  )
}
