import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { whiteboardKeys } from './queryKeys'
import * as service from '../services/whiteboards.service'

export function useBoards(archived = false) {
  return useQuery({ queryKey: whiteboardKeys.boardList(archived), queryFn: () => service.listBoards(archived) })
}

/** The board as it was when opened: the engine owns it from then on, so it is never refetched behind its back. */
export function useBoard(id: string) {
  return useQuery({
    queryKey: whiteboardKeys.board(id),
    queryFn: () => service.getBoard(id),
    staleTime: Infinity,
    gcTime: 0,
    refetchOnWindowFocus: false,
  })
}

function useBoardsMutation<V, R>(fn: (vars: V) => Promise<R>) {
  const queryClient = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => queryClient.invalidateQueries({ queryKey: whiteboardKeys.all }) })
}

export const useCreateBoard = () =>
  useBoardsMutation(({ name, templateId }: { name: string; templateId?: string }) => service.createBoard(name, templateId))

export function useTemplates(enabled: boolean) {
  return useQuery({ queryKey: whiteboardKeys.templates(), queryFn: service.listTemplates, enabled })
}

export const useSaveAsTemplate = () =>
  useBoardsMutation(({ id, name }: { id: string; name: string }) => service.saveAsTemplate(id, name))
export const useRenameBoard = () => useBoardsMutation(({ id, name }: { id: string; name: string }) => service.renameBoard(id, name))
export const useSetBoardArchived = () =>
  useBoardsMutation(({ id, archived }: { id: string; archived: boolean }) => service.setBoardArchived(id, archived))
export const useDeleteBoard = () => useBoardsMutation((id: string) => service.deleteBoard(id))
