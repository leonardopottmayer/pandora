import { withNumbers } from '@/lib/api/numbers'
import { NUMBER_FIELDS } from '../models'
import { apiClient } from '@/lib/api/client'
import type { AttachmentDto, AttachmentKind, AttachmentOwner, PendingTransactionDto } from '../models'

const BASE = '/api/v1.0/finances/attachments'

export async function listAttachments(owner: AttachmentOwner): Promise<AttachmentDto[]> {
  const { data } = await apiClient.get<AttachmentDto[]>(BASE, { params: owner })
  return withNumbers(data, NUMBER_FIELDS)
}

export async function uploadAttachment(
  owner: AttachmentOwner,
  kind: AttachmentKind,
  file: File,
): Promise<AttachmentDto> {
  const formData = new FormData()
  formData.append('file', file)
  formData.append('kind', kind)
  // `queued` is not a form field the API knows: no owner id is what queues the file.
  for (const [key, value] of Object.entries(owner)) formData.append(key, String(value))

  const { data } = await apiClient.post<AttachmentDto>(BASE, formData, {
    headers: { 'Content-Type': 'multipart/form-data' },
  })
  return withNumbers(data, NUMBER_FIELDS)
}

/** Attaches a file already in the library, without a copy (no owner id queues it). */
export async function attachFromLibrary(
  owner: AttachmentOwner,
  kind: AttachmentKind,
  libraryFileId: string,
): Promise<AttachmentDto> {
  const ids = 'queued' in owner ? {} : owner
  const { data } = await apiClient.post<AttachmentDto>(`${BASE}/from-library`, { libraryFileId, kind, ...ids })
  return withNumbers(data, NUMBER_FIELDS)
}

/** Files a queued attachment under one transaction, suggestion or statement. */
export async function assignAttachment(id: string, owner: AttachmentOwner): Promise<AttachmentDto> {
  const { data } = await apiClient.post<AttachmentDto>(`${BASE}/${id}/assign`, owner)
  return withNumbers(data, NUMBER_FIELDS)
}

/** Reads a queued receipt with the AI into a pending expense that takes the file along. */
export async function readReceipt(id: string): Promise<PendingTransactionDto> {
  const { data } = await apiClient.post<PendingTransactionDto>(`${BASE}/${id}/read`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function deleteAttachment(id: string): Promise<void> {
  await apiClient.delete(`${BASE}/${id}`)
}

/**
 * Opens an attachment in a new tab. The download route needs the Bearer token, so the browser cannot
 * follow `url` by itself: the bytes are fetched here and shown from an object URL instead. The tab is
 * opened before the fetch so the popup blocker still sees it as the user's click. Files a browser
 * cannot show (spreadsheets, OFX, CSV) are downloaded under their own name instead.
 */
export async function openAttachment(attachment: AttachmentDto): Promise<void> {
  const { contentType } = attachment
  if (!(contentType.startsWith('image/') || contentType === 'application/pdf' || contentType === 'text/plain')) {
    const { data } = await apiClient.get<Blob>(attachment.url, { responseType: 'blob' })
    const objectUrl = URL.createObjectURL(data)
    const link = document.createElement('a')
    link.href = objectUrl
    link.download = attachment.fileName
    link.click()
    setTimeout(() => URL.revokeObjectURL(objectUrl), 60_000)
    return
  }
  const tab = window.open('', '_blank')
  try {
    const { data } = await apiClient.get<Blob>(attachment.url, { responseType: 'blob' })
    const objectUrl = URL.createObjectURL(data)
    if (tab) tab.location.href = objectUrl
    else window.open(objectUrl, '_blank')
    // The new tab has loaded it long before this; revoking right away would race the load.
    setTimeout(() => URL.revokeObjectURL(objectUrl), 60_000)
  } catch (err) {
    tab?.close()
    throw err
  }
}
