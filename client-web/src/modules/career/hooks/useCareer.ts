import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { careerKeys } from './queryKeys'
import type { DocumentContent, DraftDto, LogEntryFilter, ProfileRequest, RuleSet } from '../models'
import * as service from '../services/career.service'

// The lists are small (one person's career), so each screen loads them whole and filters on the client.
export const useProfile = () => useQuery({ queryKey: careerKeys.profile(), queryFn: service.getProfile })
export const useCompanies = () => useQuery({ queryKey: careerKeys.companies(), queryFn: () => service.companies.list() })
export const usePositions = () => useQuery({ queryKey: careerKeys.positions(), queryFn: () => service.positions.list() })
export const useSalaries = () => useQuery({ queryKey: careerKeys.salaries(), queryFn: () => service.salaries.list() })
export const useProjects = () => useQuery({ queryKey: careerKeys.projects(), queryFn: () => service.projects.list() })
export const useTechnologies = () => useQuery({ queryKey: careerKeys.technologies(), queryFn: () => service.technologies.list() })
export const useAchievements = () => useQuery({ queryKey: careerKeys.achievements(), queryFn: () => service.achievements.list() })
export const useRuleProfiles = () => useQuery({ queryKey: careerKeys.ruleProfiles(), queryFn: () => service.ruleProfiles.list() })
export const useDocuments = () => useQuery({ queryKey: careerKeys.documents(), queryFn: () => service.documents.list() })
/** The rule checks of content that has settled (the caller debounces); nothing to check without rules. */
export const useDocumentCheck = (content: DocumentContent | null, rules: RuleSet | null) =>
  useQuery({
    queryKey: careerKeys.documentCheck(content, rules),
    queryFn: () => service.checkDocument(content!, rules!),
    enabled: !!content && !!rules,
    placeholderData: keepPreviousData,
  })
export const useCredentials = () => useQuery({ queryKey: careerKeys.credentials(), queryFn: () => service.credentials.list() })
/** While an import is queued or being read, ask again every few seconds (the bell shows the steps). */
export const useImports = () => useQuery({
  queryKey: careerKeys.imports(),
  queryFn: service.imports.list,
  refetchInterval: (q) => (q.state.data?.some((i) => i.status === 'queued' || i.status === 'reading') ? 3000 : false),
})
export const useDrafts = (importId?: string) => useQuery({ queryKey: careerKeys.drafts(importId), queryFn: () => service.drafts.list(importId) })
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

/** Only asks; the form shows the proposal and the user saves it. */
export const useWriteAchievement = () => useMutation({ mutationFn: service.writeAchievement })
/** Only ask: the editor shows the result and the user saves it. */
export const useGenerateDocument = () => useMutation({ mutationFn: service.generateDocument })
export const useRefineDocument = () => useMutation({ mutationFn: service.refineDocument })
export const useImportText = () => useCareerMutation((text: string) => service.imports.fromText(text))
export const useImportFile = () => useCareerMutation((file: File) => service.imports.fromFile(file))

/** The inbox's actions; each refreshes the module, since approving and merging write the records. */
export function useDraftActions() {
  return {
    update: useCareerMutation(({ id, payload }: { id: string; payload: DraftDto['payload'] }) => service.drafts.update(id, payload)),
    approve: useCareerMutation((id: string) => service.drafts.approve(id)),
    merge: useCareerMutation(({ id, targetId }: { id: string; targetId: string | null }) => service.drafts.merge(id, targetId)),
    reject: useCareerMutation((id: string) => service.drafts.reject(id)),
    approveImport: useCareerMutation((importId: string) => service.drafts.approveImport(importId)),
  }
}
