import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { QueryKey } from '@tanstack/react-query'
import { whiteboardKeys } from './queryKeys'
import * as service from '../services/whiteboards.service'

export function useBoards(archived = false) {
  return useQuery({ queryKey: whiteboardKeys.boardList(archived), queryFn: () => service.listBoards(archived) })
}

/** The board as it was when opened: the editor owns it from then on, so it is never refetched behind its back. */
export function useBoard(id: string) {
  return useQuery({
    queryKey: whiteboardKeys.board(id),
    queryFn: () => service.getBoard(id),
    staleTime: Infinity,
    gcTime: 0,
    refetchOnWindowFocus: false,
  })
}

export function useTemplates(enabled = true) {
  return useQuery({ queryKey: whiteboardKeys.templates(), queryFn: service.listTemplates, enabled })
}

export function usePackTemplates(enabled = true) {
  return useQuery({ queryKey: whiteboardKeys.packTemplates(), queryFn: service.listPackTemplates, enabled, staleTime: 5 * 60_000 })
}

function useInvalidating<V, R>(fn: (vars: V) => Promise<R>, key: QueryKey) {
  const queryClient = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => queryClient.invalidateQueries({ queryKey: key }) })
}

export const useCreateBoard = () =>
  useInvalidating(
    ({ name, templateId, packTemplate, folderId }: { name: string; templateId?: string; packTemplate?: string; folderId?: string | null }) =>
      service.createBoard(name, templateId, packTemplate, folderId),
    whiteboardKeys.boards(),
  )
export const useMoveBoard = () =>
  useInvalidating(({ id, folderId }: { id: string; folderId: string | null }) => service.moveBoard(id, folderId), whiteboardKeys.boards())

export function useFolders() {
  return useQuery({ queryKey: whiteboardKeys.folders(), queryFn: service.listFolders })
}

export const useCreateFolder = () =>
  useInvalidating(({ name, parentId }: { name: string; parentId: string | null }) => service.createFolder(name, parentId), whiteboardKeys.folders())
export const useRenameFolder = () =>
  useInvalidating(({ id, name }: { id: string; name: string }) => service.renameFolder(id, name), whiteboardKeys.folders())
export const useMoveFolder = () =>
  useInvalidating(({ id, parentId }: { id: string; parentId: string | null }) => service.moveFolder(id, parentId), whiteboardKeys.folders())
/** Its boards move too: both lists are refetched. */
export const useDeleteFolder = () => useInvalidating((id: string) => service.deleteFolder(id), whiteboardKeys.all)
export const useRenameBoard = () =>
  useInvalidating(({ id, name }: { id: string; name: string }) => service.renameBoard(id, name), whiteboardKeys.boards())
export const useSetBoardArchived = () =>
  useInvalidating(({ id, archived }: { id: string; archived: boolean }) => service.setBoardArchived(id, archived), whiteboardKeys.boards())
export const useDeleteBoard = () => useInvalidating((id: string) => service.deleteBoard(id), whiteboardKeys.boards())
export const useSaveAsTemplate = () =>
  useInvalidating(({ id, name }: { id: string; name: string }) => service.saveAsTemplate(id, name), whiteboardKeys.templates())
export const useRenameTemplate = () =>
  useInvalidating(({ id, name }: { id: string; name: string }) => service.renameTemplate(id, name), whiteboardKeys.templates())
export const useDeleteTemplate = () => useInvalidating((id: string) => service.deleteTemplate(id), whiteboardKeys.templates())
