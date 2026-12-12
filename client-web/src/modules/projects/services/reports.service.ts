import { withNumbers } from '@/lib/api/numbers'
import { NUMBER_FIELDS } from '../models'
import { apiClient } from '@/lib/api/client'
import type { DashboardDto, DashboardRequest, DashboardSummaryDto, RoadmapDto } from '../models'
import type { ReportRequest } from '../lib/reports'

const BASE = '/api/v1.0/projects'

/** Runs a report request built by `reportRequest` (the list and count widgets go through `runSavedQuery` instead). */
export async function fetchReport<T>(key: string, request: Exclude<ReportRequest, { method: 'run' }>): Promise<T> {
  const url = `${BASE}/${key}/${request.path}`
  const { data } =
    request.method === 'get' ? await apiClient.get<T>(url, { params: request.params }) : await apiClient.post<T>(url, request.body)
  return withNumbers(data, request.path === 'reports/query-chart' ? CHART_NUMBER_FIELDS : NUMBER_FIELDS)
}

/** A query chart's points carry their number in `value`. */
const CHART_NUMBER_FIELDS: ReadonlySet<string> = new Set([...NUMBER_FIELDS, 'value'])

export async function getRoadmap(key: string, levelId?: string): Promise<RoadmapDto> {
  const { data } = await apiClient.get<RoadmapDto>(`${BASE}/${key}/roadmap`, { params: levelId ? { levelId } : {} })
  return withNumbers(data, NUMBER_FIELDS)
}

const dashboards = (key: string) => `${BASE}/${key}/dashboards`

/** A widget not saved yet goes without an id: the server gives it one. */
const outgoing = (body: DashboardRequest) => ({ ...body, widgets: body.widgets.map(({ id, ...rest }) => (id ? { id, ...rest } : rest)) })

/** Mine and the ones others shared. */
export async function listDashboards(key: string): Promise<DashboardSummaryDto[]> {
  const { data } = await apiClient.get<DashboardSummaryDto[]>(dashboards(key))
  return withNumbers(data, NUMBER_FIELDS)
}

export async function getDashboard(key: string, id: string): Promise<DashboardDto> {
  const { data } = await apiClient.get<DashboardDto>(`${dashboards(key)}/${id}`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function createDashboard(key: string, body: DashboardRequest): Promise<DashboardDto> {
  const { data } = await apiClient.post<DashboardDto>(dashboards(key), outgoing(body))
  return withNumbers(data, NUMBER_FIELDS)
}

/** Replaces the name, sharing and the whole widget list; the owner only. */
export async function updateDashboard(key: string, id: string, body: DashboardRequest): Promise<DashboardDto> {
  const { data } = await apiClient.put<DashboardDto>(`${dashboards(key)}/${id}`, outgoing(body))
  return withNumbers(data, NUMBER_FIELDS)
}

export async function deleteDashboard(key: string, id: string): Promise<void> {
  await apiClient.delete(`${dashboards(key)}/${id}`)
}

export async function duplicateDashboard(key: string, id: string): Promise<DashboardDto> {
  const { data } = await apiClient.post<DashboardDto>(`${dashboards(key)}/${id}/duplicate`, {})
  return withNumbers(data, NUMBER_FIELDS)
}
