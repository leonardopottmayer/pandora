import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { libraryKeys } from '@/components/library/useLibrary'
import { projectKeys } from './queryKeys'
import type {
  CreateItemRequest,
  CreateProjectRequest,
  LinkKind,
  FieldConfig,
  FieldRequest,
  StateRequest,
  TransitionDto,
  TypeFieldRequest,
  TypeRequest,
  UpdateItemRequest,
  UpdateProjectRequest,
  UpdateTypeRequest,
} from '../models'
import * as service from '../services/projects.service'

export function useProjectList(archived = false) {
  return useQuery({ queryKey: projectKeys.list(archived), queryFn: () => service.listProjects(archived) })
}

export function useProject(key: string) {
  return useQuery({ queryKey: projectKeys.detail(key), queryFn: () => service.getProject(key) })
}

export function useItems(projectKey: string) {
  return useQuery({ queryKey: projectKeys.items(projectKey), queryFn: () => service.listItems(projectKey) })
}

export function useItem(key: string | null) {
  return useQuery({ queryKey: projectKeys.item(key ?? ''), queryFn: () => service.getItem(key!), enabled: !!key })
}

export function useItemHistory(key: string) {
  return useQuery({ queryKey: [...projectKeys.item(key), 'history'], queryFn: () => service.getHistory(key) })
}

export function useComments(key: string) {
  return useQuery({ queryKey: [...projectKeys.item(key), 'comments'], queryFn: () => service.listComments(key) })
}

export function useAttachments(key: string) {
  return useQuery({ queryKey: [...projectKeys.item(key), 'attachments'], queryFn: () => service.listAttachments(key) })
}

export function useLinks(key: string) {
  return useQuery({ queryKey: [...projectKeys.item(key), 'links'], queryFn: () => service.listLinks(key) })
}

// A write changes what several views show (the tree, the item, its history), so the whole module refreshes.
function useProjectsMutation<V, R = unknown>(fn: (vars: V) => Promise<R>) {
  const queryClient = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => queryClient.invalidateQueries({ queryKey: projectKeys.all }) })
}

export const useCreateProject = () => useProjectsMutation((body: CreateProjectRequest) => service.createProject(body))
export const useUpdateProject = () =>
  useProjectsMutation(({ key, body }: { key: string; body: UpdateProjectRequest }) => service.updateProject(key, body))
export const useSetProjectArchived = () =>
  useProjectsMutation(({ key, archived }: { key: string; archived: boolean }) => service.setProjectArchived(key, archived))
export const useDeleteProject = () => useProjectsMutation((key: string) => service.deleteProject(key))

export const useCreateItem = () =>
  useProjectsMutation(({ projectKey, body }: { projectKey: string; body: CreateItemRequest }) => service.createItem(projectKey, body))
export const useUpdateItem = () =>
  useProjectsMutation(({ key, body }: { key: string; body: UpdateItemRequest }) => service.updateItem(key, body))
export const useDeleteItem = () => useProjectsMutation((key: string) => service.deleteItem(key))

export const useAddComment = () =>
  useProjectsMutation(({ key, body }: { key: string; body: string }) => service.addComment(key, body))
export const useEditComment = () =>
  useProjectsMutation(({ key, id, body }: { key: string; id: string; body: string }) => service.editComment(key, id, body))
export const useDeleteComment = () =>
  useProjectsMutation(({ key, id }: { key: string; id: string }) => service.deleteComment(key, id))

/** An attachment change also changes the library: a new file, or where one is used. */
function useAttachmentMutation<V, R = unknown>(fn: (vars: V) => Promise<R>) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: fn,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: projectKeys.all })
      queryClient.invalidateQueries({ queryKey: libraryKeys.all })
    },
  })
}

export const useUploadAttachment = () =>
  useAttachmentMutation(({ key, file }: { key: string; file: File }) => service.uploadAttachment(key, file))
export const useAttachFromLibrary = () =>
  useAttachmentMutation(({ key, libraryFileId }: { key: string; libraryFileId: string }) => service.attachFromLibrary(key, libraryFileId))
export const useDeleteAttachment = () =>
  useAttachmentMutation(({ key, id }: { key: string; id: string }) => service.deleteAttachment(key, id))

// Process editing: `key` is the project's key.
type P<T = object> = { key: string } & T

export const useCreateLevel = () => useProjectsMutation(({ key, name }: P<{ name: string }>) => service.createLevel(key, name))
export const useRenameLevel = () =>
  useProjectsMutation(({ key, id, name }: P<{ id: string; name: string }>) => service.renameLevel(key, id, name))
export const useOrderLevels = () => useProjectsMutation(({ key, ids }: P<{ ids: string[] }>) => service.orderLevels(key, ids))
export const useDeleteLevel = () => useProjectsMutation(({ key, id }: P<{ id: string }>) => service.deleteLevel(key, id))

export const useCreateType = () => useProjectsMutation(({ key, body }: P<{ body: TypeRequest }>) => service.createType(key, body))
export const useUpdateType = () =>
  useProjectsMutation(({ key, id, body }: P<{ id: string; body: UpdateTypeRequest }>) => service.updateType(key, id, body))
export const useOrderTypes = () => useProjectsMutation(({ key, ids }: P<{ ids: string[] }>) => service.orderTypes(key, ids))
export const useDeleteType = () => useProjectsMutation(({ key, id }: P<{ id: string }>) => service.deleteType(key, id))

export const useCreateState = () =>
  useProjectsMutation(({ key, typeId, body }: P<{ typeId: string; body: StateRequest }>) => service.createState(key, typeId, body))
export const useUpdateState = () =>
  useProjectsMutation(({ key, typeId, id, body }: P<{ typeId: string; id: string; body: StateRequest }>) =>
    service.updateState(key, typeId, id, body),
  )
export const useOrderStates = () =>
  useProjectsMutation(({ key, typeId, ids }: P<{ typeId: string; ids: string[] }>) => service.orderStates(key, typeId, ids))
export const useDeleteState = () =>
  useProjectsMutation(({ key, typeId, id, moveTo }: P<{ typeId: string; id: string; moveTo?: string }>) =>
    service.deleteState(key, typeId, id, moveTo),
  )
export const useSetTransitions = () =>
  useProjectsMutation(({ key, typeId, body }: P<{ typeId: string; body: TransitionDto[] }>) => service.setTransitions(key, typeId, body))
export const useSetTypeFields = () =>
  useProjectsMutation(({ key, typeId, body }: P<{ typeId: string; body: TypeFieldRequest[] }>) => service.setTypeFields(key, typeId, body))

export const useCreateField = () => useProjectsMutation(({ key, body }: P<{ body: FieldRequest }>) => service.createField(key, body))
export const useUpdateField = () =>
  useProjectsMutation(({ key, id, body }: P<{ id: string; body: { name: string; config: FieldConfig } }>) => service.updateField(key, id, body))
export const useOrderFields = () => useProjectsMutation(({ key, ids }: P<{ ids: string[] }>) => service.orderFields(key, ids))
export const useDeleteField = () => useProjectsMutation(({ key, id }: P<{ id: string }>) => service.deleteField(key, id))

// A link writes history on the source item, so the module refreshes like any item change.
export const useAddLink = () =>
  useProjectsMutation(({ key, kind, targetKey }: { key: string; kind: LinkKind; targetKey: string }) => service.addLink(key, { kind, targetKey }))
export const useRemoveLink = () =>
  useProjectsMutation(({ key, kind, targetKey }: { key: string; kind: LinkKind; targetKey: string }) => service.removeLink(key, kind, targetKey))
