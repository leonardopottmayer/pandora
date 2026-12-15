import { useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useSearchParams } from 'react-router-dom'
import { Alert, App, Button, Empty, Input, Modal, Select, Skeleton, TreeSelect, Typography, theme } from 'antd'
import { CloudUploadOutlined, FolderAddOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { toErrorMessage } from '@/lib/api/envelope'
import type { FileCategory, LibraryCriteria, LibraryFile, LibraryFolder } from '@/components/library/models'
import {
  useChangeLibraryFolder,
  useCreateLibraryFolder,
  useDeleteLibraryFolder,
  useLibraryFiles,
  useLibraryTags,
  useLibraryTree,
  useUploadLibraryFile,
} from '@/components/library/useLibrary'
import { folderAndDescendants, folderOptions, fromFolderOption, isFolderPlace, toFolderOption, type LibraryPlace } from '@/components/library/libraryFolders'
import { LibraryCard } from '@/components/library/LibraryCard'
import { LibraryFileDrawer } from '../components/LibraryFileDrawer'
import { LibraryFolderPanel } from '@/components/library/LibraryFolderPanel'

const CATEGORIES: FileCategory[] = ['image', 'document', 'video', 'audio', 'ebook', 'archive', 'code', 'other']

type FolderDialog =
  | { mode: 'create'; parentId: string | null }
  | { mode: 'rename'; folder: LibraryFolder }
  | { mode: 'move'; folder: LibraryFolder }

/**
 * The library: every file Pandora keeps, in folders, with tags. Modules (Finances, Notes…) put theirs in
 * their own folder and keep only a reference, so a file in use cannot be deleted here.
 */
export function LibraryPage() {
  const { t } = useTranslation()
  const { message, modal } = App.useApp()
  const { token } = theme.useToken()
  const [params, setParams] = useSearchParams()
  const fileInput = useRef<HTMLInputElement>(null)

  const place: LibraryPlace = params.get('folder') ?? 'all'
  const [search, setSearch] = useState('')
  const [q, setQ] = useState('')
  const [category, setCategory] = useState<FileCategory | undefined>()
  const [tagIds, setTagIds] = useState<string[]>([])
  const [openId, setOpenId] = useState<string | null>(null)
  const [dialog, setDialog] = useState<FolderDialog | null>(null)
  const [dialogValue, setDialogValue] = useState('')

  const tree = useLibraryTree()
  const tags = useLibraryTags()
  const folders = tree.data?.folders ?? []
  const isFolder = isFolderPlace(place)
  // A search looks through every folder.
  const searching = q !== ''
  const criteria: LibraryCriteria = {
    folderId: !searching && isFolder ? place : undefined,
    root: !searching && place === 'root' ? true : undefined,
    unused: place === 'unused' ? true : undefined,
    q: q || undefined,
    category,
    tagIds: tagIds.length ? tagIds : undefined,
  }
  const files = useLibraryFiles(criteria)
  const items = files.data?.pages.flatMap((p) => p.items) ?? []

  const upload = useUploadLibraryFile()
  const createFolder = useCreateLibraryFolder()
  const changeFolder = useChangeLibraryFolder()
  const deleteFolder = useDeleteLibraryFolder()
  const currentFolderId = isFolder ? place : null

  function goTo(next: LibraryPlace) {
    setSearch('')
    setQ('')
    setParams(next === 'all' ? {} : { folder: next }, { replace: true })
  }

  async function run(action: () => Promise<unknown>) {
    try {
      await action()
      return true
    } catch (err) {
      message.error(toErrorMessage(err, t('files.library.actionError')))
      return false
    }
  }

  async function uploadFiles(list: File[]) {
    let done = 0
    for (const file of list) {
      if (await run(() => upload.mutateAsync({ file, folderId: currentFolderId }))) done++
    }
    if (done) message.success(t('files.library.uploaded', { count: done }))
  }

  function openDialog(next: FolderDialog) {
    setDialog(next)
    setDialogValue(next.mode === 'rename' ? next.folder.name : next.mode === 'move' ? toFolderOption(next.folder.parentId) : '')
  }

  async function submitDialog() {
    if (!dialog) return
    const value = dialogValue.trim()
    if (dialog.mode !== 'move' && !value) return
    const ok = await run(async () => {
      if (dialog.mode === 'create') goTo((await createFolder.mutateAsync({ name: value, parentId: dialog.parentId })).id)
      else if (dialog.mode === 'rename') await changeFolder.mutateAsync({ id: dialog.folder.id, name: value })
      else await changeFolder.mutateAsync({ id: dialog.folder.id, parentId: fromFolderOption(dialogValue) })
    })
    if (ok) setDialog(null)
  }

  function confirmDeleteFolder(folder: LibraryFolder) {
    modal.confirm({
      title: t('files.library.deleteFolderConfirm', { name: folder.name }),
      content: t('files.library.deleteFolderHint'),
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: () =>
        run(async () => {
          await deleteFolder.mutateAsync(folder.id)
          if (place === folder.id) goTo(folder.parentId ?? 'all')
        }),
    })
  }

  const placeName =
    place === 'all'
      ? t('files.library.all')
      : place === 'root'
        ? t('files.library.root')
        : place === 'unused'
          ? t('files.library.unused')
          : (folders.find((f) => f.id === place)?.name ?? '')
  const loadError = files.error ?? tree.error
  const border = `1px solid ${token.colorBorderSecondary}`

  return (
    <div className="mx-auto flex max-w-7xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('files.library.title')} description={t('files.library.intro')} />
        <div className="flex gap-2">
          <Button icon={<FolderAddOutlined />} onClick={() => openDialog({ mode: 'create', parentId: currentFolderId })}>
            {t('files.library.newFolder')}
          </Button>
          <Button type="primary" icon={<CloudUploadOutlined />} loading={upload.isPending} onClick={() => fileInput.current?.click()}>
            {t('files.library.upload')}
          </Button>
          <input
            ref={fileInput}
            type="file"
            multiple
            hidden
            aria-label={t('files.library.upload')}
            onChange={(e) => {
              void uploadFiles([...(e.target.files ?? [])])
              e.target.value = ''
            }}
          />
        </div>
      </div>

      <div className="grid grid-cols-[minmax(0,1fr)] items-start gap-6 md:grid-cols-[240px_minmax(0,1fr)]">
        <aside className="rounded-xl p-2" style={{ border, background: token.colorBgContainer }}>
          <LibraryFolderPanel
            tree={tree.data}
            place={place}
            onPlaceChange={goTo}
            folderActions={{
              onCreate: (parentId) => openDialog({ mode: 'create', parentId }),
              onRename: (folder) => openDialog({ mode: 'rename', folder }),
              onMove: (folder) => openDialog({ mode: 'move', folder }),
              onDelete: confirmDeleteFolder,
            }}
          />
        </aside>

        <section className="flex min-w-0 flex-col gap-4">
          <div className="flex flex-wrap items-center gap-3">
            <Typography.Title level={5} className="!mb-0 min-w-0 flex-1 truncate">
              {searching ? t('files.library.searchResults') : placeName}
            </Typography.Title>
            <Input.Search
              allowClear
              placeholder={t('files.library.search')}
              aria-label={t('files.library.search')}
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              onSearch={(v) => setQ(v.trim())}
              className="!w-56"
            />
            <Select
              className="w-40"
              allowClear
              value={category}
              placeholder={t('files.catalog.anyCategory')}
              onChange={setCategory}
              options={CATEGORIES.map((c) => ({ value: c, label: t(`files.category.${c}`) }))}
            />
            <Select
              mode="multiple"
              className="min-w-40"
              allowClear
              value={tagIds}
              placeholder={t('files.library.anyTag')}
              onChange={setTagIds}
              options={(tags.data ?? []).map((tag) => ({ value: tag.id, label: tag.name }))}
            />
          </div>

          {loadError ? (
            <Alert type="error" showIcon title={toErrorMessage(loadError, t('files.library.actionError'))} />
          ) : files.isLoading ? (
            <Skeleton active />
          ) : items.length === 0 ? (
            <Empty
              image={Empty.PRESENTED_IMAGE_SIMPLE}
              className="rounded-xl py-12"
              style={{ border: `1px dashed ${token.colorBorder}` }}
              description={searching ? t('files.library.searchEmpty') : t('files.library.empty')}
            />
          ) : (
            <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-4 xl:grid-cols-5">
              {items.map((file: LibraryFile) => (
                <LibraryCard key={file.id} file={file} selected={openId === file.id} onOpen={() => setOpenId(file.id)} />
              ))}
            </div>
          )}
          {files.hasNextPage && (
            <div className="text-center">
              <Button loading={files.isFetchingNextPage} onClick={() => void files.fetchNextPage()}>
                {t('files.catalog.more')}
              </Button>
            </div>
          )}
        </section>
      </div>

      <LibraryFileDrawer fileId={openId} folders={folders} onClose={() => setOpenId(null)} />

      <Modal
        open={!!dialog}
        title={
          dialog?.mode === 'create'
            ? t('files.library.newFolder')
            : dialog?.mode === 'rename'
              ? t('files.library.renameFolder')
              : t('files.library.moveFolder', { name: dialog?.folder.name })
        }
        okText={t('common.save')}
        cancelText={t('common.cancel')}
        onOk={submitDialog}
        onCancel={() => setDialog(null)}
        destroyOnHidden
      >
        {dialog?.mode === 'move' ? (
          <TreeSelect
            className="w-full"
            value={dialogValue}
            onChange={setDialogValue}
            treeDefaultExpandAll
            aria-label={t('files.library.folder')}
            treeData={folderOptions(folders, t('files.library.top'), folderAndDescendants(folders, dialog.folder.id))}
          />
        ) : (
          <Input
            autoFocus
            maxLength={100}
            value={dialogValue}
            aria-label={t('files.library.name')}
            onChange={(e) => setDialogValue(e.target.value)}
            onPressEnter={submitDialog}
          />
        )}
      </Modal>
    </div>
  )
}
