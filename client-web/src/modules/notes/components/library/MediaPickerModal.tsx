import { useTranslation } from 'react-i18next'
import { App } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import { LibraryFilePicker } from '@/components/library/LibraryFilePicker'
import type { LibraryFile } from '@/components/library/models'
import type { MediaItemDto } from '../../models'
import { useUploadMedia } from '../../hooks/useMedia'

interface MediaPickerModalProps {
  open: boolean
  /** `image` shows only pictures; otherwise every file. */
  kind: 'image' | 'file' | null
  onPick: (item: MediaItemDto) => void
  onClose: () => void
}

const BASE = '/api/v1/notes/media'

/** A library file as a note embeds it, served through the Notes media URLs. */
function toMediaItem(file: LibraryFile): MediaItemDto {
  const image = file.width != null
  return {
    id: file.id,
    kind: image ? 'image' : 'file',
    name: file.name,
    contentType: file.contentType,
    sizeBytes: file.sizeBytes,
    width: file.width,
    height: file.height,
    url: `${BASE}/${file.id}`,
    thumbnailUrl: image ? `${BASE}/${file.id}/thumbnail` : null,
  }
}

/** Picks a file of the library from inside a note — or uploads one into Library → Notes and picks it. */
export function MediaPickerModal({ open, kind, onPick, onClose }: MediaPickerModalProps) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const upload = useUploadMedia()

  return (
    <LibraryFilePicker
      open={open}
      imagesOnly={kind === 'image'}
      title={t(kind === 'image' ? 'notes.media.pickImage' : kind === 'file' ? 'notes.media.pickFile' : 'notes.media.pick')}
      uploadLabel={t('notes.media.uploadAndInsert')}
      onUpload={async (file) => {
        try {
          onPick(await upload.mutateAsync(file))
        } catch (err) {
          message.error(toErrorMessage(err, t('notes.uploadError')))
        }
      }}
      onPick={(file) => onPick(toMediaItem(file))}
      onClose={onClose}
    />
  )
}
