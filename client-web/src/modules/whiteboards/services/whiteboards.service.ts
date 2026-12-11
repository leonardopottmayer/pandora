import { apiClient } from '@/lib/api/client'
import type { BoardDto, BoardSummaryDto, UserTemplateDto } from '../models'

const BASE = '/api/v1.0/whiteboards/boards'
const TEMPLATES = '/api/v1.0/whiteboards/templates'

export async function listBoards(archived = false): Promise<BoardSummaryDto[]> {
  const { data } = await apiClient.get<BoardSummaryDto[]>(BASE, { params: { archived } })
  return data
}

export async function getBoard(id: string): Promise<BoardDto> {
  const { data } = await apiClient.get<BoardDto>(`${BASE}/${id}`)
  return data
}

/** A new board, empty or a copy of one of the user's templates. */
export async function createBoard(name: string, templateId?: string): Promise<BoardDto> {
  const { data } = await apiClient.post<BoardDto>(BASE, { name, templateId })
  return data
}

export async function renameBoard(id: string, name: string): Promise<void> {
  await apiClient.put(`${BASE}/${id}`, { name })
}

export async function setBoardArchived(id: string, archived: boolean): Promise<void> {
  await apiClient.post(`${BASE}/${id}/${archived ? 'archive' : 'unarchive'}`)
}

export async function deleteBoard(id: string): Promise<void> {
  await apiClient.delete(`${BASE}/${id}`)
}

/** The board's last picture (PNG), what the list shows as its thumbnail. */
export const pictureUrl = (id: string): string => `${BASE}/${id}/picture`

export async function listTemplates(): Promise<UserTemplateDto[]> {
  const { data } = await apiClient.get<UserTemplateDto[]>(TEMPLATES)
  return data
}

export async function renameTemplate(id: string, name: string): Promise<void> {
  await apiClient.put(`${TEMPLATES}/${id}`, { name })
}

export async function deleteTemplate(id: string): Promise<void> {
  await apiClient.delete(`${TEMPLATES}/${id}`)
}
