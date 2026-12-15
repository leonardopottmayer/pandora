import { theme, Typography } from 'antd'
import {
  FileExcelOutlined,
  FileImageOutlined,
  FileOutlined,
  FilePdfOutlined,
  FileTextOutlined,
  FileWordOutlined,
  FileZipOutlined,
} from '@ant-design/icons'
import { formatBytes } from '../lib/format'
import { useLibraryBlobUrl } from '../hooks/useLibrary'
import { contentUrl, thumbnailUrl } from '../services/library.service'
import type { LibraryFile } from '../models'

/** A file's icon by what it is, for files with no picture to show. */
function FileIcon({ contentType }: { contentType: string }) {
  const type = contentType.toLowerCase()
  const Icon = type.includes('pdf')
    ? FilePdfOutlined
    : type.includes('zip') || type.includes('compressed')
      ? FileZipOutlined
      : type.includes('word') || type.includes('document')
        ? FileWordOutlined
        : type.includes('sheet') || type.includes('excel') || type.includes('csv')
          ? FileExcelOutlined
          : type.startsWith('text/')
            ? FileTextOutlined
            : type.startsWith('image/')
              ? FileImageOutlined
              : FileOutlined
  return <Icon className="text-4xl opacity-60" />
}

/** The picture standing for a file: its thumbnail, the image itself (`original`), or an icon. */
export function LibraryPicture({ file, original = false }: { file: LibraryFile; original?: boolean }) {
  const { token } = theme.useToken()
  const path = !file.hasThumbnail ? null : original ? contentUrl(file.id) : thumbnailUrl(file.id)
  const { data: src } = useLibraryBlobUrl(path)

  if (!path) return <FileIcon contentType={file.contentType} />
  return src ? (
    <img src={src} alt={file.name} className={original ? 'max-h-full max-w-full object-contain' : 'h-full w-full object-cover'} />
  ) : (
    <span className="h-full w-full animate-pulse" style={{ background: token.colorFillTertiary }} />
  )
}

/** One file of the grid. */
export function LibraryCard({ file, selected, onOpen }: { file: LibraryFile; selected: boolean; onOpen: () => void }) {
  const { token } = theme.useToken()
  return (
    <button
      type="button"
      onClick={onOpen}
      aria-label={file.name}
      className="flex min-w-0 cursor-pointer flex-col overflow-hidden rounded-lg text-left transition-shadow hover:shadow-md"
      style={{
        border: `1px solid ${selected ? token.colorPrimary : token.colorBorderSecondary}`,
        outline: selected ? `1px solid ${token.colorPrimary}` : undefined,
        background: token.colorBgContainer,
      }}
    >
      <span className="flex aspect-[4/3] w-full items-center justify-center overflow-hidden" style={{ background: token.colorFillQuaternary }}>
        <LibraryPicture file={file} />
      </span>
      <span className="flex min-w-0 flex-col px-2.5 py-2">
        <Typography.Text className="truncate text-sm">{file.name}</Typography.Text>
        <Typography.Text type="secondary" className="truncate text-xs tabular-nums">
          {[formatBytes(file.sizeBytes), file.width && file.height ? `${file.width}×${file.height}` : null].filter(Boolean).join(' · ')}
        </Typography.Text>
      </span>
    </button>
  )
}
