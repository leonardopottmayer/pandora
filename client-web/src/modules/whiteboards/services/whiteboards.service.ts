import { apiClient } from '@/lib/api/client'
import { getAccessToken } from '@/lib/api/tokenStorage'
import i18n from '@/i18n'
import type { UploadedImage } from '../engine/host'
import type { BoardDocument } from '../engine/model'
import type { BoardDto, BoardSummaryDto, BoardVersionDto } from '../models'

const BASE = '/api/v1.0/whiteboards/boards'
export const IMAGES = '/api/v1.0/whiteboards/images'

export async function listBoards(archived = false): Promise<BoardSummaryDto[]> {
  const { data } = await apiClient.get<BoardSummaryDto[]>(BASE, { params: { archived } })
  return data
}

export async function getBoard(id: string): Promise<BoardDto> {
  const { data } = await apiClient.get<BoardDto>(`${BASE}/${id}`)
  return data
}

export async function createBoard(name: string): Promise<BoardSummaryDto> {
  const { data } = await apiClient.post<BoardSummaryDto>(BASE, { name })
  return data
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

/** Uploads an image for the user's boards (spec Q5), telling its progress from 0 to 1. */
export async function uploadImage(file: File, boardId: string, onProgress: (fraction: number) => void): Promise<UploadedImage> {
  const form = new FormData()
  form.append('file', file)
  form.append('boardId', boardId)
  const { data } = await apiClient.post<UploadedImage>(IMAGES, form, {
    headers: { 'Content-Type': 'multipart/form-data' },
    onUploadProgress: (e) => onProgress(e.total ? e.loaded / e.total : 0),
  })
  return data
}

/** Saves the whole document if the board is still at `version`; a stale version fails with Whiteboards.VersionConflict. */
export async function saveContent(id: string, document: BoardDocument, version: number): Promise<BoardVersionDto> {
  const { data } = await apiClient.put<BoardVersionDto>(`${BASE}/${id}/content`, { document, version })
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
