import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { projectKeys } from './queryKeys'
import type { CreateItemRequest, CreateProjectRequest, UpdateItemRequest, UpdateProjectRequest } from '../models'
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

export const useUploadAttachment = () =>
  useProjectsMutation(({ key, file }: { key: string; file: File }) => service.uploadAttachment(key, file))
export const useDeleteAttachment = () =>
  useProjectsMutation(({ key, id }: { key: string; id: string }) => service.deleteAttachment(key, id))
