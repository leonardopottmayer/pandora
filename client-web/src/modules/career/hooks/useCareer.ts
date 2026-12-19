import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { careerKeys } from './queryKeys'
import type { LogEntryFilter, ProfileRequest } from '../models'
import * as service from '../services/career.service'

// The lists are small (one person's career), so each screen loads them whole and filters on the client.
export const useProfile = () => useQuery({ queryKey: careerKeys.profile(), queryFn: service.getProfile })
export const useCompanies = () => useQuery({ queryKey: careerKeys.companies(), queryFn: () => service.companies.list() })
export const usePositions = () => useQuery({ queryKey: careerKeys.positions(), queryFn: () => service.positions.list() })
export const useSalaries = () => useQuery({ queryKey: careerKeys.salaries(), queryFn: () => service.salaries.list() })
export const useProjects = () => useQuery({ queryKey: careerKeys.projects(), queryFn: () => service.projects.list() })
export const useTechnologies = () => useQuery({ queryKey: careerKeys.technologies(), queryFn: () => service.technologies.list() })
export const useCredentials = () => useQuery({ queryKey: careerKeys.credentials(), queryFn: () => service.credentials.list() })
export const useLogEntries = (filter: LogEntryFilter) =>
  useQuery({ queryKey: careerKeys.logEntries(filter), queryFn: () => service.listLogEntries(filter), placeholderData: keepPreviousData })

// Technology time and usage depend on every other record, so every write refreshes the module.
function useCareerMutation<V, R>(fn: (vars: V) => Promise<R>) {
  const queryClient = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => queryClient.invalidateQueries({ queryKey: careerKeys.all }) })
}

type Crud<C, U> = {
  create: (body: C) => Promise<unknown>
  update: (id: string, body: U) => Promise<unknown>
  remove: (id: string) => Promise<void>
}

/** Create, update and delete of one resource: `save` creates without an id and updates with one. */
export function useCareerWrites<C, U>(api: Crud<C, U>) {
  const save = useCareerMutation(({ id, body }: { id?: string; body: C | U }) =>
    id ? api.update(id, body as U) : api.create(body as C))
  const remove = useCareerMutation((id: string) => api.remove(id))
  return { save, remove }
}

export const useUpdateProfile = () => useCareerMutation((body: ProfileRequest) => service.updateProfile(body))
export const useCreateTechnology = () => useCareerMutation((name: string) => service.technologies.create({ name }))
