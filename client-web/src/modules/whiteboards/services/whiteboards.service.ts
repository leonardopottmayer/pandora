import { apiClient } from '@/lib/api/client'
import { getAccessToken } from '@/lib/api/tokenStorage'
import i18n from '@/i18n'
import type { Rect } from '../engine/geometry'
import type { BoardDocument } from '../engine/model'
import type { BoardDto, BoardHistoryEntryDto, FolderDto, BoardHistoryVersionDto, BoardSummaryDto, PackDto, PackItemDto, PackTemplateDto, UserTemplateDto } from '../models'

const BASE = '/api/v1.0/whiteboards/boards'
const TEMPLATES = '/api/v1.0/whiteboards/templates'
const PACKS = '/api/v1.0/whiteboards/packs'

export async function listBoards(archived = false): Promise<BoardSummaryDto[]> {
  const { data } = await apiClient.get<BoardSummaryDto[]>(BASE, { params: { archived } })
  return data
}

export async function getBoard(id: string): Promise<BoardDto> {
  const { data } = await apiClient.get<BoardDto>(`${BASE}/${id}`)
  return data
}

/** A new board, empty or a copy of one of the user's templates. */
export async function createBoard(name: string, templateId?: string, packTemplate?: string, folderId?: string | null): Promise<BoardDto> {
  const { data } = await apiClient.post<BoardDto>(BASE, { name, templateId, packTemplate, folderId })
  return data
}

/** Into a folder, or to the root (null). */
export async function moveBoard(id: string, folderId: string | null): Promise<void> {
  await apiClient.put(`${BASE}/${id}/folder`, { folderId })
}

const FOLDERS = '/api/v1.0/whiteboards/folders'

export async function listFolders(): Promise<FolderDto[]> {
  const { data } = await apiClient.get<FolderDto[]>(FOLDERS)
  return data
}

export async function createFolder(name: string, parentId: string | null): Promise<FolderDto> {
  const { data } = await apiClient.post<FolderDto>(FOLDERS, { name, parentId })
  return data
}

export async function renameFolder(id: string, name: string): Promise<void> {
  await apiClient.put(`${FOLDERS}/${id}`, { name })
}

/** Into another folder, or to the root (null); the server refuses a folder of its own. */
export async function moveFolder(id: string, parentId: string | null): Promise<void> {
  await apiClient.put(`${FOLDERS}/${id}/parent`, { parentId })
}

/** Deletes the folder; its boards and folders move to its parent. */
export async function deleteFolder(id: string): Promise<void> {
  await apiClient.delete(`${FOLDERS}/${id}`)
}

export async function renameBoard(id: string, name: string): Promise<void> {
  await apiClient.put(`${BASE}/${id}`, { name })
}

export async function setBoardArchived(id: string, archived: boolean): Promise<void> {
  await apiClient.post(`${BASE}/${id}/${archived ? 'archive' : 'unarchive'}`)
}

export async function deleteBoard(id: string): Promise<void> {
  await apiClient.delete(`${BASE}/${id}`)
}

/** Saves the whole document; refused with `Whiteboards.VersionConflict` when another save got there first. */
export async function saveContent(id: string, document: BoardDocument, version: number): Promise<{ version: number }> {
  const { data } = await apiClient.put<{ version: number }>(`${BASE}/${id}/content`, { document, version })
  return data
}

/**
 * The last save when the page is closing: a keepalive request outlives the page, axios' does not.
 * ponytail: no token refresh here; an expired token loses this one save (the 1.5 s autosave ran before it).
 */
export function saveContentOnExit(id: string, document: BoardDocument, version: number): void {
  const body = JSON.stringify({ document, version })
  // Browsers cap keepalive bodies at 64 KB: bigger boards rely on the autosave that already ran.
  if (body.length > 60_000) return
  void fetch(`${apiClient.defaults.baseURL ?? ''}${BASE}/${id}/content`, {
    method: 'PUT',
    keepalive: true,
    headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${getAccessToken()}`, 'Accept-Language': i18n.language },
    body,
  })
}

/** The picture the web keeps of the board: a PNG, the document version it shows and the board area it covers. */
export async function uploadPicture(id: string, png: Blob, version: number, area: Rect): Promise<void> {
  const form = new FormData()
  form.append('file', png, 'picture.png')
  form.append('version', String(version))
  for (const key of ['x', 'y', 'w', 'h'] as const) form.append(key, String(area[key]))
  await apiClient.put(pictureUrl(id), form, { headers: { 'Content-Type': 'multipart/form-data' } })
}

/** The board's last picture (PNG), what the list shows as its thumbnail. */
export const pictureUrl = (id: string): string => `${BASE}/${id}/picture`

/**
 * The API writes version numbers (longs) as strings; only these two fields are read back, so the board document
 * inside a version stays as it came.
 */
const withVersionNumbers = <T extends BoardHistoryEntryDto>(v: T): T => ({
  ...v,
  number: Number(v.number),
  restoredFrom: v.restoredFrom == null ? null : Number(v.restoredFrom),
})

/** The board's history, newest first. ponytail: the first 100 only; page with `before` when boards keep more. */
export async function listVersions(id: string): Promise<BoardHistoryEntryDto[]> {
  const { data } = await apiClient.get<BoardHistoryEntryDto[]>(`${BASE}/${id}/versions`)
  return data.map(withVersionNumbers)
}

export async function getVersion(id: string, number: number): Promise<BoardHistoryVersionDto> {
  const { data } = await apiClient.get<BoardHistoryVersionDto>(`${BASE}/${id}/versions/${number}`)
  return withVersionNumbers(data)
}

/** "Save version": keeps the board as last saved, with a name. */
export async function saveVersion(id: string, name: string): Promise<void> {
  await apiClient.post(`${BASE}/${id}/versions`, { name })
}

/** Names a version; an empty name clears it. */
export async function renameVersion(id: string, number: number, name: string): Promise<void> {
  await apiClient.patch(`${BASE}/${id}/versions/${number}`, { name })
}

/** Makes a version the board's document if the board is still at `expectedVersion`; the board's state before is kept. */
export async function restoreVersion(id: string, number: number, expectedVersion: number): Promise<void> {
  await apiClient.post(`${BASE}/${id}/versions/${number}/restore`, { expectedVersion })
}

export async function listTemplates(): Promise<UserTemplateDto[]> {
  const { data } = await apiClient.get<UserTemplateDto[]>(TEMPLATES)
  return data
}

export async function listPackTemplates(): Promise<PackTemplateDto[]> {
  const { data } = await apiClient.get<PackTemplateDto[]>(`${TEMPLATES}/packs`)
  return data
}

/** Copies the board, as last saved, into a new template of the user. */
export async function saveAsTemplate(id: string, name: string): Promise<void> {
  await apiClient.post(`${BASE}/${id}/save-as-template`, { name })
}

export async function renameTemplate(id: string, name: string): Promise<void> {
  await apiClient.put(`${TEMPLATES}/${id}`, { name })
}

export async function deleteTemplate(id: string): Promise<void> {
  await apiClient.delete(`${TEMPLATES}/${id}`)
}

/** The packs the user can use, Pandora's first. */
export async function listPacks(): Promise<PackDto[]> {
  const { data } = await apiClient.get<PackDto[]>(PACKS)
  return data
}

export async function listPackItems(id: string): Promise<PackItemDto[]> {
  const { data } = await apiClient.get<PackItemDto[]>(`${PACKS}/${id}/items`)
  return data
}

const IMAGES = '/api/v1.0/whiteboards/images'

/** Uploads an image for a board; the answer has its id and its size in pixels. */
export async function uploadImage(file: File, boardId: string): Promise<{ id: string; name: string; width: number; height: number }> {
  const form = new FormData()
  form.append('file', file)
  form.append('boardId', boardId)
  const { data } = await apiClient.post<{ id: string; name: string; width: number; height: number }>(IMAGES, form, {
    headers: { 'Content-Type': 'multipart/form-data' },
  })
  return data
}

/** Makes an image already in the library available to the board, without a copy; the answer is as an upload's. */
export async function addLibraryImage(libraryFileId: string, boardId: string): Promise<{ id: string; name: string; width: number; height: number }> {
  const { data } = await apiClient.post<{ id: string; name: string; width: number; height: number }>(`${IMAGES}/from-library`, { libraryFileId, boardId })
  return data
}

/** An image's bitmap: its preview (the library thumbnail, at most 400 px a side) or the original. */
export async function loadImage(id: string, size: 'preview' | 'original'): Promise<ImageBitmap> {
  const { data } = await apiClient.get<Blob>(`${IMAGES}/${id}${size === 'preview' ? '/preview' : ''}`, { responseType: 'blob' })
  return createImageBitmap(data)
}

export type DiagramFormat = 'mermaid' | 'drawio'

/** Mermaid code or a draw.io file as board items placed from (0, 0), with what was left out; no board changes. */
export async function importDiagram(format: DiagramFormat, source: string): Promise<{ items: Record<string, unknown>[]; warnings: string[] }> {
  const { data } = await apiClient.post<{ items: Record<string, unknown>[]; warnings: string[] }>('/api/v1.0/whiteboards/import', { format, source })
  return data
}
