import { withNumbers } from '@/lib/api/numbers'
import { NUMBER_FIELDS } from '../models'
import { apiClient } from '@/lib/api/client'
import type { AreaDto, BacklogDto, CapacityRequest, IterationDto, IterationRequest, MemberDto, ReleaseDto, ReleaseRequest, SprintDto } from '../models'
import { getItem, updateItem } from './projects.service'

const BASE = '/api/v1.0/projects'
const iterations = (key: string) => `${BASE}/${key}/iterations`
const iteration = (key: string, id: string) => `${iterations(key)}/${id}`

/** The level's items by rank; `iterationId` 'none' keeps only those in no iteration. */
export async function getBacklog(key: string, levelId: string, showCompleted: boolean, iterationId?: string): Promise<BacklogDto> {
  const { data } = await apiClient.get<BacklogDto>(`${BASE}/${key}/backlogs/${levelId}`, { params: { showCompleted, iterationId } })
  return withNumbers(data, NUMBER_FIELDS)
}

/** Ranks the item right after `afterKey` / right before `beforeKey`. */
export async function rankItem(itemKey: string, body: { afterKey?: string; beforeKey?: string }): Promise<{ rank: string }> {
  const { data } = await apiClient.post<{ rank: string }>(`${BASE}/items/${itemKey}/rank`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

/** The iteration tree. */
export async function listIterations(key: string): Promise<IterationDto[]> {
  const { data } = await apiClient.get<IterationDto[]>(iterations(key))
  return withNumbers(data, NUMBER_FIELDS)
}

export async function createIteration(key: string, body: IterationRequest & { parentId: string | null }): Promise<IterationDto> {
  const { data } = await apiClient.post<IterationDto>(iterations(key), body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function updateIteration(key: string, id: string, body: IterationRequest & { daysOff: string[] }): Promise<IterationDto> {
  const { data } = await apiClient.put<IterationDto>(iteration(key, id), body)
  return withNumbers(data, NUMBER_FIELDS)
}

/** `position` is 0-based among the new siblings. */
export async function moveIteration(key: string, id: string, body: { parentId: string | null; position: number }): Promise<IterationDto[]> {
  const { data } = await apiClient.post<IterationDto[]>(`${iteration(key, id)}/move`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

/** Removes the subtree; its items lose their iteration. */
export async function deleteIteration(key: string, id: string): Promise<void> {
  await apiClient.delete(iteration(key, id))
}

export async function startSprint(key: string, id: string): Promise<IterationDto> {
  const { data } = await apiClient.post<IterationDto>(`${iteration(key, id)}/start`)
  return withNumbers(data, NUMBER_FIELDS)
}

/** Closes the sprint; its unfinished items go to `moveTo`, or back to the backlog when null. */
export async function closeSprint(key: string, id: string, moveTo: string | null): Promise<{ moved: number }> {
  const { data } = await apiClient.post<{ moved: number }>(`${iteration(key, id)}/close`, { moveTo })
  return withNumbers(data, NUMBER_FIELDS)
}

export async function getSprint(key: string, id: string): Promise<SprintDto> {
  const { data } = await apiClient.get<SprintDto>(`${iteration(key, id)}/sprint`)
  return withNumbers(data, NUMBER_FIELDS)
}

/** Replaces the sprint's capacity rows. */
export async function setCapacity(key: string, id: string, rows: CapacityRequest[]): Promise<SprintDto> {
  const { data } = await apiClient.put<SprintDto>(`${iteration(key, id)}/capacity`, rows)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function listMembers(key: string): Promise<MemberDto[]> {
  const { data } = await apiClient.get<MemberDto[]>(`${BASE}/${key}/members`)
  return withNumbers(data, NUMBER_FIELDS)
}

/**
 * Moves an item to an iteration (null: the backlog). There is no endpoint for the iteration alone, so the item is
 * read and saved whole with its current version; custom values are left as they are.
 */
export async function setItemIteration(itemKey: string, iterationId: string | null): Promise<void> {
  const i = await getItem(itemKey)
  const day = (v: string | null) => v?.slice(0, 10) ?? null
  await updateItem(itemKey, {
    version: i.version,
    itemTypeId: i.itemTypeId,
    stateId: i.stateId,
    reason: i.reason,
    parentId: i.parentId,
    title: i.title,
    description: i.description,
    acceptanceCriteria: i.acceptanceCriteria,
    priority: i.priority,
    assigneeId: i.assigneeId,
    storyPoints: i.storyPoints,
    originalWork: i.originalWork,
    remainingWork: i.remainingWork,
    completedWork: i.completedWork,
    startDate: day(i.startDate),
    dueDate: day(i.dueDate),
    targetDate: day(i.targetDate),
    tags: i.tags,
    custom: {},
    iterationId,
    areaId: i.areaId,
    releaseId: i.releaseId,
  })
}

// Areas: a tree like the iterations' (Backend › Identity).
const areas = (key: string) => `${BASE}/${key}/areas`

export async function listAreas(key: string): Promise<AreaDto[]> {
  const { data } = await apiClient.get<AreaDto[]>(areas(key))
  return withNumbers(data, NUMBER_FIELDS)
}

export async function createArea(key: string, body: { name: string; parentId: string | null }): Promise<AreaDto> {
  const { data } = await apiClient.post<AreaDto>(areas(key), body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function updateArea(key: string, id: string, body: { name: string }): Promise<AreaDto> {
  const { data } = await apiClient.put<AreaDto>(`${areas(key)}/${id}`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

/** `position` is 0-based among the new siblings. */
export async function moveArea(key: string, id: string, body: { parentId: string | null; position: number }): Promise<void> {
  await apiClient.post(`${areas(key)}/${id}/move`, body)
}

/** Removes the subtree; its items lose their area. */
export async function deleteArea(key: string, id: string): Promise<void> {
  await apiClient.delete(`${areas(key)}/${id}`)
}

const releases = (key: string) => `${BASE}/${key}/releases`

export async function listReleases(key: string): Promise<ReleaseDto[]> {
  const { data } = await apiClient.get<ReleaseDto[]>(releases(key))
  return withNumbers(data, NUMBER_FIELDS)
}

export async function createRelease(key: string, body: ReleaseRequest): Promise<ReleaseDto> {
  const { data } = await apiClient.post<ReleaseDto>(releases(key), body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function updateRelease(key: string, id: string, body: ReleaseRequest): Promise<ReleaseDto> {
  const { data } = await apiClient.put<ReleaseDto>(`${releases(key)}/${id}`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

/** Its items lose their release. */
export async function deleteRelease(key: string, id: string): Promise<void> {
  await apiClient.delete(`${releases(key)}/${id}`)
}
