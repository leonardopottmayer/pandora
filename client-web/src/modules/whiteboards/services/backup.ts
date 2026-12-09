import { fetchBlob } from '@/lib/api/blob'
import type { BoardDocument, BoardItem } from '../engine/model'
import { createBoard, getBoard, IMAGES, saveContent, uploadImage } from './whiteboards.service'

/** The backup file (W5 D5): a board's title, its document and its images, one JSON file. */
export interface BoardBackup {
  format: 'pandora-board'
  version: 1
  title: string
  document: BoardDocument
  images: { id: string; name: string; type: string; data: string }[]
}

export const BACKUP_FORMAT = 'pandora-board'
export const BACKUP_VERSION = 1
/** Past this many bytes of images, the web asks before exporting. */
export const BACKUP_WARN_BYTES = 50 * 1024 * 1024

/** The ids of the uploaded images a document's image items name, once each. */
export function imageIds(document: BoardDocument): string[] {
  return [...new Set(document.items.filter((item) => item.type === 'image' && typeof item.image === 'string').map((item) => item.image as string))]
}

/** Each image's original, fetched; the caller checks their size before {@link buildBackup}. */
export async function fetchImages(document: BoardDocument): Promise<Map<string, Blob>> {
  const blobs = new Map<string, Blob>()
  for (const id of imageIds(document)) blobs.set(id, await fetchBlob(`${IMAGES}/${id}`))
  return blobs
}

export async function buildBackup(title: string, document: BoardDocument, blobs: Map<string, Blob>): Promise<Blob> {
  const names = new Map(document.items.filter((item) => item.type === 'image').map((item) => [item.image as string, String(item.name ?? 'image')]))
  const images = await Promise.all(
    [...blobs].map(async ([id, blob]) => ({ id, name: names.get(id) ?? 'image', type: blob.type || 'image/png', data: toBase64(new Uint8Array(await blob.arrayBuffer())) })),
  )
  const backup: BoardBackup = { format: BACKUP_FORMAT, version: BACKUP_VERSION, title, document, images }
  return new Blob([JSON.stringify(backup)], { type: 'application/json' })
}

/** A backup file read back; throws `'format'` or `'version'` for a file the web cannot take. */
export function readBackup(text: string): BoardBackup {
  let raw: unknown
  try {
    raw = JSON.parse(text)
  } catch {
    throw new Error('format')
  }
  const backup = raw as Partial<BoardBackup> | null
  if (!backup || backup.format !== BACKUP_FORMAT || !backup.document || !Array.isArray(backup.document.items)) throw new Error('format')
  if (typeof backup.version !== 'number' || backup.version > BACKUP_VERSION) throw new Error('version')
  return { ...backup, title: typeof backup.title === 'string' ? backup.title : '', images: Array.isArray(backup.images) ? backup.images : [] } as BoardBackup
}

/** The document with each image item naming its new image id. */
export function remapImages(document: BoardDocument, ids: Map<string, string>): BoardDocument {
  const items = document.items.map((item): BoardItem => (item.type === 'image' && ids.has(item.image as string) ? { ...item, image: ids.get(item.image as string) } : item))
  return { ...document, items }
}

/** A new board from a backup: created, its images uploaded again, the document saved naming them. Its id. */
export async function importBackup(backup: BoardBackup, name: string): Promise<string> {
  const board = await createBoard(name)
  const ids = new Map<string, string>()
  for (const image of backup.images) {
    const file = new File([fromBase64(image.data)], image.name, { type: image.type })
    ids.set(image.id, (await uploadImage(file, board.id, () => {})).id)
  }
  const { version } = await getBoard(board.id)
  await saveContent(board.id, remapImages(backup.document, ids), version)
  return board.id
}

function toBase64(bytes: Uint8Array): string {
  let text = ''
  for (let i = 0; i < bytes.length; i += 0x8000) text += String.fromCharCode(...bytes.subarray(i, i + 0x8000))
  return btoa(text)
}

function fromBase64(data: string): Uint8Array<ArrayBuffer> {
  const text = atob(data)
  const bytes = new Uint8Array(text.length)
  for (let i = 0; i < text.length; i++) bytes[i] = text.charCodeAt(i)
  return bytes
}
