import { withNumbers } from '@/lib/api/numbers'
import { NUMBER_FIELDS } from '../models'
import { apiClient } from '@/lib/api/client'
import type { BulkEditRequest, QueryDto, QueryResultDto, SavedQueryDto, SavedQueryRequest } from '../models'

const BASE = '/api/v1.0/projects'
const queries = (key: string) => `${BASE}/${key}/queries`

/** Runs a query tree or its text (exactly one). */
export async function runQuery(key: string, body: { query: QueryDto } | { text: string }): Promise<QueryResultDto> {
  const { data } = await apiClient.post<QueryResultDto>(`${BASE}/${key}/query`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

/** The text as a query (filter and sort); a syntax error answers `Queries.Syntax` with its position. */
export async function parseQuery(key: string, text: string): Promise<QueryDto> {
  const { data } = await apiClient.post<{ query: QueryDto }>(`${BASE}/${key}/query/parse`, { text })
  return data.query
}

export async function formatQuery(key: string, query: QueryDto): Promise<string> {
  const { data } = await apiClient.post<{ text: string }>(`${BASE}/${key}/query/format`, { query })
  return data.text
}

/** Mine and the ones others shared. */
export async function listSavedQueries(key: string): Promise<SavedQueryDto[]> {
  const { data } = await apiClient.get<SavedQueryDto[]>(queries(key))
  return withNumbers(data, NUMBER_FIELDS)
}

export async function createSavedQuery(key: string, body: SavedQueryRequest): Promise<SavedQueryDto> {
  const { data } = await apiClient.post<SavedQueryDto>(queries(key), body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function updateSavedQuery(key: string, id: string, body: SavedQueryRequest): Promise<SavedQueryDto> {
  const { data } = await apiClient.put<SavedQueryDto>(`${queries(key)}/${id}`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function deleteSavedQuery(key: string, id: string): Promise<void> {
  await apiClient.delete(`${queries(key)}/${id}`)
}

/** All or nothing: the first refused item fails the whole call with its key in the message. */
export async function bulkEdit(key: string, body: BulkEditRequest): Promise<{ updated: number }> {
  const { data } = await apiClient.post<{ updated: number }>(`${BASE}/${key}/items/bulk`, body)
  return withNumbers(data, NUMBER_FIELDS)
}
