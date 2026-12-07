import { apiClient } from '@/lib/api/client'
import type {
  AttachmentDto,
  BacklogLevelDto,
  CommentDto,
  CustomFieldDto,
  FieldConfig,
  FieldRequest,
  ItemLinkDto,
  ItemTypeDto,
  LinkKind,
  ItemTypeFieldDto,
  StateRequest,
  TransitionDto,
  TypeFieldRequest,
  TypeRequest,
  UpdateTypeRequest,
  CreateItemRequest,
  CreateProjectRequest,
  ProjectDetailDto,
  ProjectDto,
  RevisionDto,
  UpdateItemRequest,
  UpdateProjectRequest,
  WorkItemDto,
  WorkItemSummaryDto,
} from '../models'

const BASE = '/api/v1.0/projects'
const item = (key: string) => `${BASE}/items/${key}`

export async function listProjects(archived = false): Promise<ProjectDto[]> {
  const { data } = await apiClient.get<ProjectDto[]>(BASE, { params: { archived } })
  return data
}

export async function getProject(key: string): Promise<ProjectDetailDto> {
  const { data } = await apiClient.get<ProjectDetailDto>(`${BASE}/${key}`)
  return data
}

export async function createProject(body: CreateProjectRequest): Promise<ProjectDto> {
  const { data } = await apiClient.post<ProjectDto>(BASE, body)
  return data
}

export async function updateProject(key: string, body: UpdateProjectRequest): Promise<ProjectDto> {
  const { data } = await apiClient.put<ProjectDto>(`${BASE}/${key}`, body)
  return data
}

export async function setProjectArchived(key: string, archived: boolean): Promise<void> {
  await apiClient.post(`${BASE}/${key}/${archived ? 'archive' : 'unarchive'}`)
}

export async function deleteProject(key: string): Promise<void> {
  await apiClient.delete(`${BASE}/${key}`)
}

export async function listItems(projectKey: string): Promise<WorkItemSummaryDto[]> {
  const { data } = await apiClient.get<WorkItemSummaryDto[]>(`${BASE}/${projectKey}/items`)
  return data
}

export async function createItem(projectKey: string, body: CreateItemRequest): Promise<WorkItemDto> {
  const { data } = await apiClient.post<WorkItemDto>(`${BASE}/${projectKey}/items`, body)
  return data
}

export async function getItem(key: string): Promise<WorkItemDto> {
  const { data } = await apiClient.get<WorkItemDto>(item(key))
  return data
}

export async function updateItem(key: string, body: UpdateItemRequest): Promise<WorkItemDto> {
  const { data } = await apiClient.put<WorkItemDto>(item(key), body)
  return data
}

export async function deleteItem(key: string): Promise<void> {
  await apiClient.delete(item(key))
}

export async function getHistory(key: string): Promise<RevisionDto[]> {
  const { data } = await apiClient.get<RevisionDto[]>(`${item(key)}/history`)
  return data
}

export async function listComments(key: string): Promise<CommentDto[]> {
  const { data } = await apiClient.get<CommentDto[]>(`${item(key)}/comments`)
  return data
}

export async function addComment(key: string, body: string): Promise<CommentDto> {
  const { data } = await apiClient.post<CommentDto>(`${item(key)}/comments`, { body })
  return data
}

export async function editComment(key: string, id: string, body: string): Promise<CommentDto> {
  const { data } = await apiClient.put<CommentDto>(`${item(key)}/comments/${id}`, { body })
  return data
}

export async function deleteComment(key: string, id: string): Promise<void> {
  await apiClient.delete(`${item(key)}/comments/${id}`)
}

export async function listAttachments(key: string): Promise<AttachmentDto[]> {
  const { data } = await apiClient.get<AttachmentDto[]>(`${item(key)}/attachments`)
  return data
}

export async function uploadAttachment(key: string, file: File): Promise<AttachmentDto> {
  const formData = new FormData()
  formData.append('file', file)
  const { data } = await apiClient.post<AttachmentDto>(`${item(key)}/attachments`, formData, {
    headers: { 'Content-Type': 'multipart/form-data' },
  })
  return data
}

export async function deleteAttachment(key: string, id: string): Promise<void> {
  await apiClient.delete(`${item(key)}/attachments/${id}`)
}

/** Opens an attachment in a new tab: the route needs the Bearer token, so the bytes come through here. */
export async function openAttachment(key: string, id: string): Promise<void> {
  const tab = window.open('', '_blank')
  try {
    const { data } = await apiClient.get<Blob>(`${item(key)}/attachments/${id}`, { responseType: 'blob' })
    const objectUrl = URL.createObjectURL(data)
    if (tab) tab.location.href = objectUrl
    else window.open(objectUrl, '_blank')
    setTimeout(() => URL.revokeObjectURL(objectUrl), 60_000)
  } catch (err) {
    tab?.close()
    throw err
  }
}

export async function listLinks(key: string): Promise<ItemLinkDto[]> {
  const { data } = await apiClient.get<ItemLinkDto[]>(`${item(key)}/links`)
  return data
}

export async function addLink(key: string, body: { kind: LinkKind; targetKey: string }): Promise<void> {
  await apiClient.post(`${item(key)}/links`, body)
}

export async function removeLink(key: string, kind: LinkKind, targetKey: string): Promise<void> {
  await apiClient.delete(`${item(key)}/links`, { params: { kind, targetKey } })
}

// Process (levels, types, states, transitions, custom fields); every route needs the project's admin role.
const process = (key: string) => `${BASE}/${key}/process`

export async function createLevel(key: string, name: string): Promise<BacklogLevelDto> {
  const { data } = await apiClient.post<BacklogLevelDto>(`${process(key)}/levels`, { name })
  return data
}

export async function renameLevel(key: string, id: string, name: string): Promise<BacklogLevelDto> {
  const { data } = await apiClient.put<BacklogLevelDto>(`${process(key)}/levels/${id}`, { name })
  return data
}

export async function orderLevels(key: string, ids: string[]): Promise<BacklogLevelDto[]> {
  const { data } = await apiClient.put<BacklogLevelDto[]>(`${process(key)}/levels/order`, { ids })
  return data
}

export async function deleteLevel(key: string, id: string): Promise<void> {
  await apiClient.delete(`${process(key)}/levels/${id}`)
}

export async function createType(key: string, body: TypeRequest): Promise<ItemTypeDto> {
  const { data } = await apiClient.post<ItemTypeDto>(`${process(key)}/types`, body)
  return data
}

export async function updateType(key: string, id: string, body: UpdateTypeRequest): Promise<ItemTypeDto> {
  const { data } = await apiClient.put<ItemTypeDto>(`${process(key)}/types/${id}`, body)
  return data
}

export async function orderTypes(key: string, ids: string[]): Promise<ItemTypeDto[]> {
  const { data } = await apiClient.put<ItemTypeDto[]>(`${process(key)}/types/order`, { ids })
  return data
}

export async function deleteType(key: string, id: string): Promise<void> {
  await apiClient.delete(`${process(key)}/types/${id}`)
}

export async function createState(key: string, typeId: string, body: StateRequest): Promise<ItemTypeDto> {
  const { data } = await apiClient.post<ItemTypeDto>(`${process(key)}/types/${typeId}/states`, body)
  return data
}

export async function updateState(key: string, typeId: string, id: string, body: StateRequest): Promise<ItemTypeDto> {
  const { data } = await apiClient.put<ItemTypeDto>(`${process(key)}/types/${typeId}/states/${id}`, body)
  return data
}

export async function orderStates(key: string, typeId: string, ids: string[]): Promise<ItemTypeDto> {
  const { data } = await apiClient.put<ItemTypeDto>(`${process(key)}/types/${typeId}/states/order`, { ids })
  return data
}

/** `moveTo` is required when items are in the state: they move there. */
export async function deleteState(key: string, typeId: string, id: string, moveTo?: string): Promise<ItemTypeDto> {
  const { data } = await apiClient.delete<ItemTypeDto>(`${process(key)}/types/${typeId}/states/${id}`, {
    params: moveTo ? { moveTo } : undefined,
  })
  return data
}

/** Replaces the type's whole set; an empty list allows any move. */
export async function setTransitions(key: string, typeId: string, body: TransitionDto[]): Promise<ItemTypeDto> {
  const { data } = await apiClient.put<ItemTypeDto>(`${process(key)}/types/${typeId}/transitions`, body)
  return data
}

export async function setTypeFields(key: string, typeId: string, body: TypeFieldRequest[]): Promise<ItemTypeFieldDto[]> {
  const { data } = await apiClient.put<ItemTypeFieldDto[]>(`${process(key)}/types/${typeId}/fields`, body)
  return data
}

export async function createField(key: string, body: FieldRequest): Promise<CustomFieldDto> {
  const { data } = await apiClient.post<CustomFieldDto>(`${process(key)}/fields`, body)
  return data
}

export async function updateField(key: string, id: string, body: { name: string; config: FieldConfig }): Promise<CustomFieldDto> {
  const { data } = await apiClient.put<CustomFieldDto>(`${process(key)}/fields/${id}`, body)
  return data
}

export async function orderFields(key: string, ids: string[]): Promise<CustomFieldDto[]> {
  const { data } = await apiClient.put<CustomFieldDto[]>(`${process(key)}/fields/order`, { ids })
  return data
}

export async function deleteField(key: string, id: string): Promise<void> {
  await apiClient.delete(`${process(key)}/fields/${id}`)
}
