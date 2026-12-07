import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { todayIn } from '@/lib/today'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { projectKeys } from './queryKeys'
import type { DashboardRequest, SavedQueryDto } from '../models'
import { isIncomplete, reportRequest, type ReportSpec } from '../lib/reports'
import * as service from '../services/reports.service'
import { runQuery } from '../services/queries.service'

/**
 * A report's numbers, for the Reports page and for a dashboard widget alike. Windows end today in the account's
 * zone. The list and count widgets run their saved query (`saved` gives its tree).
 */
export function useReport<T>(key: string, spec: ReportSpec, saved?: SavedQueryDto[]) {
  const { timeZone } = usePreferences()
  const request = reportRequest(spec, todayIn(timeZone).format('YYYY-MM-DD'))
  const query = request.method === 'run' ? saved?.find((q) => q.id === request.savedQueryId) : undefined
  return useQuery({
    queryKey: projectKeys.report(key, request),
    enabled: !isIncomplete(spec) && (request.method !== 'run' || !!query),
    queryFn: () =>
      request.method === 'run'
        ? (runQuery(key, { query: query!.query }) as unknown as Promise<T>)
        : service.fetchReport<T>(key, request),
  })
}

export function useRoadmap(key: string, levelId: string | undefined) {
  return useQuery({ queryKey: projectKeys.roadmap(key, levelId), queryFn: () => service.getRoadmap(key, levelId) })
}

export function useDashboards(key: string) {
  return useQuery({ queryKey: projectKeys.dashboards(key), queryFn: () => service.listDashboards(key) })
}

export function useDashboard(key: string, id: string | undefined) {
  return useQuery({ queryKey: projectKeys.dashboard(key, id ?? ''), queryFn: () => service.getDashboard(key, id!), enabled: !!id })
}

function useDashboardMutation<V, R = unknown>(key: string, fn: (vars: V) => Promise<R>) {
  const queryClient = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => queryClient.invalidateQueries({ queryKey: projectKeys.dashboards(key) }) })
}

export const useCreateDashboard = (key: string) => useDashboardMutation(key, (body: DashboardRequest) => service.createDashboard(key, body))
export const useUpdateDashboard = (key: string) =>
  useDashboardMutation(key, ({ id, body }: { id: string; body: DashboardRequest }) => service.updateDashboard(key, id, body))
export const useDeleteDashboard = (key: string) => useDashboardMutation(key, (id: string) => service.deleteDashboard(key, id))
export const useDuplicateDashboard = (key: string) => useDashboardMutation(key, (id: string) => service.duplicateDashboard(key, id))
