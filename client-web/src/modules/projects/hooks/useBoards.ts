import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { projectKeys } from './queryKeys'
import type { BoardKind, ColumnRequest, ColumnStateMapping, MoveCardRequest, UpdateBoardRequest } from '../models'
import * as service from '../services/boards.service'

/** The project's boards, or only those of `kind`. */
export function useBoards(key: string, kind?: BoardKind) {
  return useQuery({
    queryKey: projectKeys.boards(key),
    queryFn: () => service.listBoards(key),
    select: (boards) => (kind ? boards.filter((b) => b.kind === kind) : boards),
  })
}

export function useBoard(key: string, id: string | undefined, iterationId?: string) {
  return useQuery({
    queryKey: projectKeys.board(key, id ?? '', iterationId),
    queryFn: () => service.getBoard(key, id!, iterationId),
    enabled: !!id,
  })
}

// A board change shows on the board list and the board; a card move changes the item too. The module refreshes.
function useBoardMutation<V, R = unknown>(fn: (vars: V) => Promise<R>) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: fn,
    // Settled, not success: a refused move refetches the board so it shows the truth again.
    onSettled: () => queryClient.invalidateQueries({ queryKey: projectKeys.all }),
  })
}

// `key` is the project's key, `id` the board's.
type B<T = object> = { key: string; id: string } & T

export const useCreateBoard = () =>
  useBoardMutation(({ key, body }: { key: string; body: { backlogLevelId: string; name: string } }) => service.createBoard(key, body))
export const useUpdateBoard = () =>
  useBoardMutation(({ key, id, body }: B<{ body: UpdateBoardRequest }>) => service.updateBoard(key, id, body))
export const useDeleteBoard = () => useBoardMutation(({ key, id }: B) => service.deleteBoard(key, id))

export const useAddColumn = () =>
  useBoardMutation(({ key, id, body }: B<{ body: ColumnRequest & { parentId: string | null } }>) => service.addColumn(key, id, body))
export const useUpdateColumn = () =>
  useBoardMutation(({ key, id, columnId, body }: B<{ columnId: string; body: ColumnRequest }>) => service.updateColumn(key, id, columnId, body))
export const useMoveColumn = () =>
  useBoardMutation(({ key, id, columnId, body }: B<{ columnId: string; body: { parentId: string | null; position: number } }>) =>
    service.moveColumn(key, id, columnId, body),
  )
export const useDeleteColumn = () =>
  useBoardMutation(({ key, id, columnId }: B<{ columnId: string }>) => service.deleteColumn(key, id, columnId))
export const useMapColumnStates = () =>
  useBoardMutation(({ key, id, columnId, body }: B<{ columnId: string; body: ColumnStateMapping[] }>) =>
    service.mapColumnStates(key, id, columnId, body),
  )

export const useAddLane = () => useBoardMutation(({ key, id, name }: B<{ name: string }>) => service.addLane(key, id, name))
export const useRenameLane = () =>
  useBoardMutation(({ key, id, laneId, name }: B<{ laneId: string; name: string }>) => service.renameLane(key, id, laneId, name))
export const useOrderLanes = () => useBoardMutation(({ key, id, ids }: B<{ ids: string[] }>) => service.orderLanes(key, id, ids))
export const useDeleteLane = () => useBoardMutation(({ key, id, laneId }: B<{ laneId: string }>) => service.deleteLane(key, id, laneId))

export const useMoveCard = () => useBoardMutation(({ key, id, body }: B<{ body: MoveCardRequest }>) => service.moveCard(key, id, body))
