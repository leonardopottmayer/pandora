import { apiClient } from '@/lib/api/client'
import { withNumbers } from '@/lib/api/numbers'
import { NUMBER_FIELDS } from './models'
import type {
  LibraryCriteria,
  LibraryFile,
  LibraryFileChange,
  LibraryFileDetail,
  LibraryFolder,
  LibraryTag,
  LibraryTree,
  LibraryFilePage,
} from './models'

const BASE = '/api/v1/files/library'

/** Files a list asks for at a time. */
const PAGE_SIZE = 100

export const contentUrl = (id: string) => `${BASE}/${id}/content`
export const thumbnailUrl = (id: string) => `${BASE}/${id}/thumbnail`

export async function getTree(): Promise<LibraryTree> {
  const { data } = await apiClient.get<LibraryTree>(`${BASE}/folders`)
  return data
}

export async function listFiles(criteria: LibraryCriteria, skip = 0): Promise<LibraryFilePage> {
  const { data } = await apiClient.get<LibraryFilePage>(BASE, {
    params: { ...criteria, skip, take: PAGE_SIZE },
  })
  return withNumbers(data, NUMBER_FIELDS)
}

export async function getFile(id: string): Promise<LibraryFileDetail> {
  const { data } = await apiClient.get<LibraryFileDetail>(`${BASE}/${id}`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function upload(file: File, folderId: string | null): Promise<LibraryFile> {
  const form = new FormData()
  form.append('file', file)
  if (folderId) form.append('folderId', folderId)
  const { data } = await apiClient.post<LibraryFile>(BASE, form, { headers: { 'Content-Type': 'multipart/form-data' } })
  return withNumbers(data, NUMBER_FIELDS)
}

export async function changeFile(id: string, change: LibraryFileChange): Promise<LibraryFile> {
  const { data } = await apiClient.put<LibraryFile>(`${BASE}/${id}`, change)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function deleteFile(id: string): Promise<void> {
  await apiClient.delete(`${BASE}/${id}`)
}

export async function createFolder(name: string, parentId: string | null): Promise<LibraryFolder> {
  const { data } = await apiClient.post<LibraryFolder>(`${BASE}/folders`, { name, parentId })
  return data
}

/** Renames with `name`; otherwise moves under `parentId` (null: to the top). */
export async function changeFolder(id: string, change: { name?: string; parentId?: string | null }): Promise<LibraryFolder> {
  const { data } = await apiClient.put<LibraryFolder>(`${BASE}/folders/${id}`, change)
  return data
}

export async function deleteFolder(id: string): Promise<void> {
  await apiClient.delete(`${BASE}/folders/${id}`)
}

export async function listTags(): Promise<LibraryTag[]> {
  const { data } = await apiClient.get<LibraryTag[]>(`${BASE}/tags`)
  return data
}

export async function createTag(name: string): Promise<LibraryTag> {
  const { data } = await apiClient.post<LibraryTag>(`${BASE}/tags`, { name })
  return data
}
