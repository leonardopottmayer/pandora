import { withNumbers } from '@/lib/api/numbers'
import { NUMBER_FIELDS } from '../models'
import { apiClient } from '@/lib/api/client'
import type {
  CreateTagRequest,
  LinkTagRequest,
  TaggableEntityType,
  TagDto,
  TagLinkDto,
  UpdateTagRequest,
} from '../models'

const BASE = '/api/v1.0/finances/tags'

export async function listTags(): Promise<TagDto[]> {
  const { data } = await apiClient.get<TagDto[]>(BASE)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function createTag(body: CreateTagRequest): Promise<TagDto> {
  const { data } = await apiClient.post<TagDto>(BASE, body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function updateTag(id: string, body: UpdateTagRequest): Promise<TagDto> {
  const { data } = await apiClient.put<TagDto>(`${BASE}/${id}`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function deleteTag(id: string): Promise<void> {
  await apiClient.delete(`${BASE}/${id}`)
}

/** Ids of the tags on one entity. */
export async function getEntityTags(entityType: TaggableEntityType, entityId: string): Promise<string[]> {
  const { data } = await apiClient.get<string[]>(`${BASE}/entities/${entityType}/${entityId}`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function getTagLinks(id: string): Promise<TagLinkDto[]> {
  const { data } = await apiClient.get<TagLinkDto[]>(`${BASE}/${id}/links`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function linkTag(id: string, body: LinkTagRequest): Promise<TagLinkDto> {
  const { data } = await apiClient.post<TagLinkDto>(`${BASE}/${id}/links`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function unlinkTag(
  id: string,
  entityType: TaggableEntityType,
  entityId: string,
): Promise<void> {
  await apiClient.delete(`${BASE}/${id}/links/${entityType}/${entityId}`)
}
