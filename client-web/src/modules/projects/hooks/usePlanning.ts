import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { projectKeys } from './queryKeys'
import type { CapacityRequest, IterationRequest, ReleaseRequest } from '../models'
import * as service from '../services/planning.service'

export function useBacklog(key: string, levelId: string | undefined, showCompleted: boolean) {
  return useQuery({
    queryKey: projectKeys.backlog(key, levelId ?? '', showCompleted),
    queryFn: () => service.getBacklog(key, levelId!, showCompleted),
    enabled: !!levelId,
  })
}

export function useIterations(key: string) {
  return useQuery({ queryKey: projectKeys.iterations(key), queryFn: () => service.listIterations(key) })
}

export function useSprint(key: string, id: string | undefined) {
  return useQuery({ queryKey: projectKeys.sprint(key, id ?? ''), queryFn: () => service.getSprint(key, id!), enabled: !!id })
}

export function useMembers(key: string) {
  return useQuery({ queryKey: projectKeys.members(key), queryFn: () => service.listMembers(key) })
}

export function useAreas(key: string) {
  return useQuery({ queryKey: projectKeys.areas(key), queryFn: () => service.listAreas(key) })
}

export function useReleases(key: string) {
  return useQuery({ queryKey: projectKeys.releases(key), queryFn: () => service.listReleases(key) })
}

// Planning changes show on backlogs, sprints, boards and items. Settled, not success: a refusal refetches the truth.
function usePlanningMutation<V, R = unknown>(fn: (vars: V) => Promise<R>) {
  const queryClient = useQueryClient()
  return useMutation({ mutationFn: fn, onSettled: () => queryClient.invalidateQueries({ queryKey: projectKeys.all }) })
}

// `key` is the project's key, `id` the iteration's.
type I<T = object> = { key: string; id: string } & T

export const useRankItem = () =>
  usePlanningMutation(({ itemKey, afterKey, beforeKey }: { itemKey: string; afterKey?: string; beforeKey?: string }) =>
    service.rankItem(itemKey, { afterKey, beforeKey }),
  )
export const useSetItemIteration = () =>
  usePlanningMutation(({ itemKey, iterationId }: { itemKey: string; iterationId: string | null }) => service.setItemIteration(itemKey, iterationId))

export const useCreateIteration = () =>
  usePlanningMutation(({ key, body }: { key: string; body: IterationRequest & { parentId: string | null } }) => service.createIteration(key, body))
export const useUpdateIteration = () =>
  usePlanningMutation(({ key, id, body }: I<{ body: IterationRequest & { daysOff: string[] } }>) => service.updateIteration(key, id, body))
export const useMoveIteration = () =>
  usePlanningMutation(({ key, id, body }: I<{ body: { parentId: string | null; position: number } }>) => service.moveIteration(key, id, body))
export const useDeleteIteration = () => usePlanningMutation(({ key, id }: I) => service.deleteIteration(key, id))
export const useStartSprint = () => usePlanningMutation(({ key, id }: I) => service.startSprint(key, id))
export const useCloseSprint = () => usePlanningMutation(({ key, id, moveTo }: I<{ moveTo: string | null }>) => service.closeSprint(key, id, moveTo))
export const useSetCapacity = () => usePlanningMutation(({ key, id, rows }: I<{ rows: CapacityRequest[] }>) => service.setCapacity(key, id, rows))

// `key` is the project's key, `id` the area's or release's.
export const useCreateArea = () =>
  usePlanningMutation(({ key, body }: { key: string; body: { name: string; parentId: string | null } }) => service.createArea(key, body))
export const useUpdateArea = () => usePlanningMutation(({ key, id, name }: I<{ name: string }>) => service.updateArea(key, id, { name }))
export const useMoveArea = () =>
  usePlanningMutation(({ key, id, body }: I<{ body: { parentId: string | null; position: number } }>) => service.moveArea(key, id, body))
export const useDeleteArea = () => usePlanningMutation(({ key, id }: I) => service.deleteArea(key, id))

export const useCreateRelease = () =>
  usePlanningMutation(({ key, body }: { key: string; body: ReleaseRequest }) => service.createRelease(key, body))
export const useUpdateRelease = () => usePlanningMutation(({ key, id, body }: I<{ body: ReleaseRequest }>) => service.updateRelease(key, id, body))
export const useDeleteRelease = () => usePlanningMutation(({ key, id }: I) => service.deleteRelease(key, id))
