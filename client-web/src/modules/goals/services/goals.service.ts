import { withNumbers } from '@/lib/api/numbers'
import { NUMBER_FIELDS } from '../models'
import { apiClient } from '@/lib/api/client'
import type { AddEntryRequest, CreateGoalRequest, GoalDto, GoalEntryDto, GoalSourceOptions, UpdateGoalRequest } from '../models'

const BASE = '/api/v1.0/goals'

export async function listGoals(archived = false): Promise<GoalDto[]> {
  const { data } = await apiClient.get<GoalDto[]>(BASE, { params: { archived } })
  return withNumbers(data, NUMBER_FIELDS)
}

export async function listSources(): Promise<GoalSourceOptions> {
  const { data } = await apiClient.get<GoalSourceOptions>(`${BASE}/sources`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function createGoal(body: CreateGoalRequest): Promise<GoalDto> {
  const { data } = await apiClient.post<GoalDto>(BASE, body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function updateGoal(id: string, body: UpdateGoalRequest): Promise<GoalDto> {
  const { data } = await apiClient.put<GoalDto>(`${BASE}/${id}`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function setGoalArchived(id: string, archived: boolean): Promise<void> {
  await apiClient.post(`${BASE}/${id}/${archived ? 'archive' : 'unarchive'}`)
}

export async function deleteGoal(id: string): Promise<void> {
  await apiClient.delete(`${BASE}/${id}`)
}

/** Entries from `from` to `to` (inclusive, the user's days), of every goal or of one. */
export async function listEntries(from: string, to: string, goalId?: string): Promise<GoalEntryDto[]> {
  const { data } = await apiClient.get<GoalEntryDto[]>(`${BASE}/entries`, { params: { from, to, goalId } })
  return withNumbers(data, NUMBER_FIELDS)
}

export async function addEntry(goalId: string, body: AddEntryRequest): Promise<GoalEntryDto> {
  const { data } = await apiClient.post<GoalEntryDto>(`${BASE}/${goalId}/entries`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function deleteEntry(goalId: string, entryId: string): Promise<void> {
  await apiClient.delete(`${BASE}/${goalId}/entries/${entryId}`)
}
