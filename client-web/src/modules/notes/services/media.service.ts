import { withNumbers } from '@/lib/api/numbers'
import { NUMBER_FIELDS } from '../models'
import { apiClient } from '@/lib/api/client'
import type { MediaItemDto } from '../models'

const BASE = '/api/v1/notes/media'

/** Adds a file to the library, in its Notes folder. */
export async function uploadMedia(file: File): Promise<MediaItemDto> {
  const formData = new FormData()
  formData.append('file', file)

  const { data } = await apiClient.post<MediaItemDto>(BASE, formData, {
    headers: { 'Content-Type': 'multipart/form-data' },
  })
  return withNumbers(data, NUMBER_FIELDS)
}

/** The library files behind these ids; ids that are not the user's are left out. */
export async function lookupMedia(ids: string[]): Promise<MediaItemDto[]> {
  const { data } = await apiClient.get<MediaItemDto[]>(`${BASE}/lookup`, {
    params: { ids },
    paramsSerializer: { indexes: null },
  })
  return withNumbers(data, NUMBER_FIELDS)
}

// The bytes come through the shared authenticated download helpers; these names are what the notes
// code calls them.
export { fetchBlob as fetchMediaBlob, downloadBlob as downloadMedia } from '@/lib/api/blob'
