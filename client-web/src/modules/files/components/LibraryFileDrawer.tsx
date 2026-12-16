import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router-dom'
import { App, Button, Drawer, Grid, Input, Select, Spin, Tooltip, TreeSelect, Typography, theme } from 'antd'
import { DeleteOutlined, DownloadOutlined } from '@ant-design/icons'
import { downloadBlob } from '@/lib/api/blob'
import { toErrorMessage } from '@/lib/api/envelope'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { formatBytes } from '../lib/format'
import { folderOptions, fromFolderOption, toFolderOption } from '@/components/library/libraryFolders'
import { useChangeLibraryFile, useCreateLibraryTag, useDeleteLibraryFile, useLibraryFile, useLibraryTags } from '@/components/library/useLibrary'
import { contentUrl } from '@/components/library/library.service'
import type { LibraryFolder } from '@/components/library/models'
import { LibraryPicture } from '@/components/library/LibraryCard'

/**
 * One library file up close: preview, name, folder, tags, where it is used, download and delete.
 * A file in use cannot be deleted: the usages show where to remove it first.
 */
export function LibraryFileDrawer({ fileId, folders, onClose }: { fileId: string | null; folders: LibraryFolder[]; onClose: () => void }) {
  const { timeZone } = usePreferences()
  const { t, i18n } = useTranslation()
  const { message, modal } = App.useApp()
  const { token } = theme.useToken()
  const isMobile = Grid.useBreakpoint().md === false
  const navigate = useNavigate()
  const detail = useLibraryFile(fileId)
  const tags = useLibraryTags()
  const change = useChangeLibraryFile()
  const createTag = useCreateLibraryTag()
  const remove = useDeleteLibraryFile()
  const [name, setName] = useState('')
  const [shownId, setShownId] = useState<string | null>(null)

  const file = detail.data?.file
  const usages = detail.data?.usages ?? []
  // Another file opened: start the name field from its name (render-phase adjustment).
  if (file && file.id !== shownId) {
    setShownId(file.id)
    setName(file.name)
  }

  async function run(action: () => Promise<unknown>) {
    try {
      await action()
    } catch (err) {
      message.error(toErrorMessage(err, t('files.library.actionError')))
    }
  }

  function saveName() {
    const trimmed = name.trim()
    if (!file || !trimmed || trimmed === file.name) return setName(file?.name ?? '')
    void run(() => change.mutateAsync({ id: file.id, name: trimmed }))
  }

  /** Values the user typed that match no tag become new tags. */
  function saveTags(values: string[]) {
    if (!file) return
    void run(async () => {
      const known = new Map((tags.data ?? []).map((tag) => [tag.id, tag]))
      const ids: string[] = []
      for (const value of values) ids.push(known.has(value) ? value : (await createTag.mutateAsync(value)).id)
      await change.mutateAsync({ id: file.id, tagIds: ids })
    })
  }

  function confirmDelete() {
    if (!file) return
    modal.confirm({
      title: t('files.library.deleteConfirm', { name: file.name }),
      content: t('files.library.deleteHint'),
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: () =>
        run(async () => {
          await remove.mutateAsync(file.id)
          onClose()
        }),
    })
  }

  const row = (label: string, value: string | null) =>
    value && (
      <div className="flex justify-between gap-4 py-1.5 text-sm" style={{ borderTop: `1px solid ${token.colorBorderSecondary}` }}>
        <Typography.Text type="secondary">{label}</Typography.Text>
        <Typography.Text className="truncate text-right">{value}</Typography.Text>
      </div>
    )

  return (
    <Drawer
      open={!!fileId}
      onClose={onClose}
      title={t('files.library.details')}
      placement={isMobile ? 'bottom' : 'right'}
      size={isMobile ? '85%' : 420}
    >
      {!file ? (
        <Spin className="block py-16 text-center" />
      ) : (
        <div className="flex flex-col gap-4">
          <div className="flex h-64 items-center justify-center overflow-hidden rounded-lg" style={{ background: token.colorFillQuaternary }}>
            <LibraryPicture file={file} original />
          </div>

          <Input
            value={name}
            maxLength={255}
            aria-label={t('files.library.name')}
            onChange={(e) => setName(e.target.value)}
            onBlur={saveName}
            onPressEnter={(e) => (e.target as HTMLInputElement).blur()}
          />

          <div className="flex flex-col gap-1.5">
            <Typography.Text type="secondary" className="text-xs">
              {t('files.library.folder')}
            </Typography.Text>
            <TreeSelect
              value={toFolderOption(file.folderId)}
              treeData={folderOptions(folders, t('files.library.root'))}
              treeDefaultExpandAll
              aria-label={t('files.library.folder')}
              onChange={(value: string) => {
                const folderId = fromFolderOption(value)
                void run(() => change.mutateAsync(folderId ? { id: file.id, folderId } : { id: file.id, toRoot: true }))
              }}
            />
          </div>

          <div className="flex flex-col gap-1.5">
            <Typography.Text type="secondary" className="text-xs">
              {t('files.library.tags')}
            </Typography.Text>
            <Select
              mode="tags"
              value={file.tagIds}
              aria-label={t('files.library.tags')}
              placeholder={t('files.library.tagsPlaceholder')}
              onChange={saveTags}
              options={(tags.data ?? []).map((tag) => ({ value: tag.id, label: tag.name }))}
              optionFilterProp="label"
            />
          </div>

          <div className="flex flex-wrap gap-2">
            <Button icon={<DownloadOutlined />} onClick={() => run(() => downloadBlob(contentUrl(file.id), file.name))}>
              {t('files.library.download')}
            </Button>
            <Tooltip title={usages.length ? t('files.library.inUseHint') : undefined}>
              <Button danger icon={<DeleteOutlined />} disabled={usages.length > 0} onClick={confirmDelete}>
                {t('common.delete')}
              </Button>
            </Tooltip>
          </div>

          <div className="flex flex-col gap-1.5">
            <Typography.Text type="secondary" className="text-xs">
              {usages.length ? t('files.library.usedIn', { count: usages.length }) : t('files.library.notUsed')}
            </Typography.Text>
            {usages.map((usage, i) => (
              <button
                key={i}
                type="button"
                disabled={!usage.url}
                className="flex cursor-pointer items-center gap-2 rounded px-1.5 py-1 text-left hover:bg-[var(--ant-color-fill-tertiary)]"
                onClick={() => usage.url && navigate(usage.url)}
              >
                <Typography.Text type="secondary" className="text-xs">
                  {t(`files.library.modules.${usage.module}`, { defaultValue: usage.module })}
                </Typography.Text>
                <Typography.Text className="truncate">{usage.label}</Typography.Text>
              </button>
            ))}
          </div>

          <div className="flex flex-col">
            {row(t('files.library.category'), t(`files.category.${file.category}`))}
            {row(t('files.library.size'), formatBytes(file.sizeBytes))}
            {row(t('files.library.dimensions'), file.width && file.height ? `${file.width} × ${file.height}` : null)}
            {row(t('files.library.originalName'), detail.data!.originalFileName)}
            {row(t('files.library.uploadedAt'), new Date(file.createdAt).toLocaleString(i18n.language, { timeZone }))}
          </div>
        </div>
      )}
    </Drawer>
  )
}
