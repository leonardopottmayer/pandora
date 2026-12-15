import { useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Alert, Button, Empty, Input, Modal, Skeleton } from 'antd'
import { CloudUploadOutlined } from '@ant-design/icons'
import { useLibraryFiles, useLibraryTree } from './useLibrary'
import { isFolderPlace, type LibraryPlace } from './libraryFolders'
import { LibraryCard } from './LibraryCard'
import { LibraryFolderPanel } from './LibraryFolderPanel'
import type { LibraryFile } from './models'

interface LibraryFilePickerProps {
  open: boolean
  title: string
  /** Only pictures, for a cover or an icon. */
  imagesOnly?: boolean
  /** The module's own upload, which files the new one in its folder; the picker picks it right after. */
  uploadLabel: string
  onUpload: (file: File) => Promise<void>
  onPick: (file: LibraryFile) => void
  onClose: () => void
}

/** Picks a file of the library for a module, or uploads one through that module first. */
export function LibraryFilePicker({ open, title, imagesOnly, uploadLabel, onUpload, onPick, onClose }: LibraryFilePickerProps) {
  const { t } = useTranslation()
  const fileInput = useRef<HTMLInputElement>(null)
  const [place, setPlace] = useState<LibraryPlace>('all')
  const [search, setSearch] = useState('')
  const [q, setQ] = useState('')
  const [uploading, setUploading] = useState(false)
  const searching = q !== ''

  const tree = useLibraryTree()
  const files = useLibraryFiles({
    folderId: !searching && isFolderPlace(place) ? place : undefined,
    root: !searching && place === 'root' ? true : undefined,
    unused: place === 'unused' ? true : undefined,
    q: q || undefined,
    category: imagesOnly ? 'image' : undefined,
  })
  const items = files.data?.pages.flatMap((p) => p.items) ?? []
  const loadError = files.error ?? tree.error

  async function upload(file: File) {
    setUploading(true)
    try {
      await onUpload(file)
    } finally {
      setUploading(false)
    }
  }

  return (
    <Modal open={open} onCancel={onClose} footer={null} width={960} title={title} destroyOnHidden>
      <div className="grid grid-cols-[minmax(0,1fr)] gap-4 md:grid-cols-[200px_minmax(0,1fr)]">
        <div className="hidden md:block">
          <LibraryFolderPanel tree={tree.data} place={place} onPlaceChange={setPlace} />
        </div>

        <div className="flex min-w-0 flex-col gap-3">
          <div className="flex gap-2">
            <Input.Search
              allowClear
              autoFocus
              placeholder={t('files.library.search')}
              aria-label={t('files.library.search')}
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              onSearch={(v) => setQ(v.trim())}
            />
            <Button icon={<CloudUploadOutlined />} loading={uploading} onClick={() => fileInput.current?.click()}>
              {uploadLabel}
            </Button>
            <input
              ref={fileInput}
              type="file"
              hidden
              aria-label={uploadLabel}
              accept={imagesOnly ? 'image/*' : undefined}
              onChange={(e) => {
                const file = e.target.files?.[0]
                e.target.value = ''
                if (file) void upload(file)
              }}
            />
          </div>

          <div className="flex max-h-[60vh] flex-col gap-3 overflow-auto">
            {loadError ? (
              <Alert type="error" showIcon title={loadError.message} />
            ) : files.isLoading ? (
              <Skeleton active />
            ) : items.length === 0 ? (
              <Empty
                image={Empty.PRESENTED_IMAGE_SIMPLE}
                description={t(searching ? 'files.library.searchEmpty' : 'files.library.empty')}
              />
            ) : (
              <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-4">
                {items.map((file) => (
                  <LibraryCard key={file.id} file={file} selected={false} onOpen={() => onPick(file)} />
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
          </div>
        </div>
      </div>
    </Modal>
  )
}
