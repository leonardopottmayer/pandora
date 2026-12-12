import { withNumbers } from '@/lib/api/numbers'
import { NUMBER_FIELDS } from '../models'
import { apiClient } from '@/lib/api/client'
import type { BoardCardDto, BoardDto, BoardSummaryDto, ColumnRequest, ColumnStateMapping, MoveCardRequest, UpdateBoardRequest } from '../models'

const boards = (key: string) => `/api/v1.0/projects/${key}/boards`
const board = (key: string, id: string) => `${boards(key)}/${id}`

/** The project's boards; the first read creates the default board of each level. */
export async function listBoards(key: string): Promise<BoardSummaryDto[]> {
  const { data } = await apiClient.get<BoardSummaryDto[]>(boards(key))
  return withNumbers(data, NUMBER_FIELDS)
}

export async function createBoard(key: string, body: { backlogLevelId: string; name: string }): Promise<BoardDto> {
  const { data } = await apiClient.post<BoardDto>(boards(key), body)
  return withNumbers(data, NUMBER_FIELDS)
}

/** A sprint board shows the items of `iterationId` (none without it); kanban boards ignore it. */
export async function getBoard(key: string, id: string, iterationId?: string): Promise<BoardDto> {
  const { data } = await apiClient.get<BoardDto>(board(key, id), { params: { iterationId } })
  return withNumbers(data, NUMBER_FIELDS)
}

export async function updateBoard(key: string, id: string, body: UpdateBoardRequest): Promise<BoardDto> {
  const { data } = await apiClient.put<BoardDto>(board(key, id), body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function deleteBoard(key: string, id: string): Promise<void> {
  await apiClient.delete(board(key, id))
}

export async function addColumn(key: string, id: string, body: ColumnRequest & { parentId: string | null }): Promise<BoardDto> {
  const { data } = await apiClient.post<BoardDto>(`${board(key, id)}/columns`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function updateColumn(key: string, id: string, columnId: string, body: ColumnRequest): Promise<BoardDto> {
  const { data } = await apiClient.put<BoardDto>(`${board(key, id)}/columns/${columnId}`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

/** `position` is 0-based among the new siblings. */
export async function moveColumn(key: string, id: string, columnId: string, body: { parentId: string | null; position: number }): Promise<BoardDto> {
  const { data } = await apiClient.post<BoardDto>(`${board(key, id)}/columns/${columnId}/move`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function deleteColumn(key: string, id: string, columnId: string): Promise<BoardDto> {
  const { data } = await apiClient.delete<BoardDto>(`${board(key, id)}/columns/${columnId}`)
  return withNumbers(data, NUMBER_FIELDS)
}

/** Replaces the leaf's mappings: one state per item type. */
export async function mapColumnStates(key: string, id: string, columnId: string, body: ColumnStateMapping[]): Promise<BoardDto> {
  const { data } = await apiClient.put<BoardDto>(`${board(key, id)}/columns/${columnId}/states`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function addLane(key: string, id: string, name: string): Promise<BoardDto> {
  const { data } = await apiClient.post<BoardDto>(`${board(key, id)}/lanes`, { name })
  return withNumbers(data, NUMBER_FIELDS)
}

export async function renameLane(key: string, id: string, laneId: string, name: string): Promise<BoardDto> {
  const { data } = await apiClient.put<BoardDto>(`${board(key, id)}/lanes/${laneId}`, { name })
  return withNumbers(data, NUMBER_FIELDS)
}

export async function orderLanes(key: string, id: string, ids: string[]): Promise<BoardDto> {
  const { data } = await apiClient.put<BoardDto>(`${board(key, id)}/lanes/order`, { ids })
  return withNumbers(data, NUMBER_FIELDS)
}

/** The lane's cards go to the default lane. */
export async function deleteLane(key: string, id: string, laneId: string): Promise<BoardDto> {
  const { data } = await apiClient.delete<BoardDto>(`${board(key, id)}/lanes/${laneId}`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function moveCard(key: string, id: string, body: MoveCardRequest): Promise<BoardCardDto> {
  const { data } = await apiClient.post<BoardCardDto>(`${board(key, id)}/move`, body)
  return withNumbers(data, NUMBER_FIELDS)
}
