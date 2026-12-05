import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { goalKeys } from './queryKeys'
import type { AddEntryRequest, CreateGoalRequest, UpdateGoalRequest } from '../models'
import * as service from '../services/goals.service'

export function useGoals(archived = false) {
  return useQuery({ queryKey: goalKeys.goalList(archived), queryFn: () => service.listGoals(archived) })
}

/** What a goal can follow in Finances (G2); only fetched while the form is open. */
export function useGoalSources(enabled: boolean) {
  return useQuery({ queryKey: goalKeys.sources(), queryFn: service.listSources, enabled })
}

export function useGoalEntries(from: string, to: string, goalId?: string, enabled = true) {
  return useQuery({
    queryKey: goalKeys.entryList({ from, to, goalId }),
    queryFn: () => service.listEntries(from, to, goalId),
    placeholderData: keepPreviousData,
    enabled,
  })
}

// Every write touches what the screens derive from goals and entries together, so all of it refreshes.
function useGoalsMutation<V>(fn: (vars: V) => Promise<unknown>) {
  const queryClient = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => queryClient.invalidateQueries({ queryKey: goalKeys.all }) })
}

export const useCreateGoal = () => useGoalsMutation((body: CreateGoalRequest) => service.createGoal(body))
export const useUpdateGoal = () =>
  useGoalsMutation(({ id, body }: { id: string; body: UpdateGoalRequest }) => service.updateGoal(id, body))
export const useSetGoalArchived = () =>
  useGoalsMutation(({ id, archived }: { id: string; archived: boolean }) => service.setGoalArchived(id, archived))
export const useDeleteGoal = () => useGoalsMutation((id: string) => service.deleteGoal(id))
export const useAddEntry = () =>
  useGoalsMutation(({ goalId, body }: { goalId: string; body: AddEntryRequest }) => service.addEntry(goalId, body))
export const useDeleteEntry = () =>
  useGoalsMutation(({ goalId, entryId }: { goalId: string; entryId: string }) => service.deleteEntry(goalId, entryId))
