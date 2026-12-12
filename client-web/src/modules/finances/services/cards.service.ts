import { withNumbers } from '@/lib/api/numbers'
import { NUMBER_FIELDS } from '../models'
import { apiClient } from '@/lib/api/client'
import type {
  CardAvailableLimitDto,
  CardDto,
  CardNumberDto,
  CardNumberRequest,
  CardStatementDto,
  CreateCardRequest,
  InstallmentPlanDto,
  SetEntityTagsRequest,
  UpdateCardRequest,
} from '../models'

const BASE = '/api/v1.0/finances/cards'

export interface ListCardsParams {
  includeArchived?: boolean
  tags?: string[]
}

export async function listCards(params: ListCardsParams = {}): Promise<CardDto[]> {
  const { data } = await apiClient.get<CardDto[]>(BASE, {
    params: { includeArchived: params.includeArchived, tags: params.tags },
  })
  return withNumbers(data, NUMBER_FIELDS)
}

export async function getCard(id: string): Promise<CardDto> {
  const { data } = await apiClient.get<CardDto>(`${BASE}/${id}`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function createCard(body: CreateCardRequest): Promise<CardDto> {
  const { data } = await apiClient.post<CardDto>(BASE, body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function updateCard(id: string, body: UpdateCardRequest): Promise<CardDto> {
  const { data } = await apiClient.put<CardDto>(`${BASE}/${id}`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function deleteCard(id: string): Promise<void> {
  await apiClient.delete(`${BASE}/${id}`)
}

export async function archiveCard(id: string): Promise<CardDto> {
  const { data } = await apiClient.post<CardDto>(`${BASE}/${id}/archive`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function unarchiveCard(id: string): Promise<CardDto> {
  const { data } = await apiClient.post<CardDto>(`${BASE}/${id}/unarchive`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function createCardNumber(cardId: string, body: CardNumberRequest): Promise<CardNumberDto> {
  const { data } = await apiClient.post<CardNumberDto>(`${BASE}/${cardId}/numbers`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function updateCardNumber(cardId: string, numberId: string, body: CardNumberRequest): Promise<CardNumberDto> {
  const { data } = await apiClient.put<CardNumberDto>(`${BASE}/${cardId}/numbers/${numberId}`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

/** Resolves to `true` when deleted, `false` when archived because a transaction used it. */
export async function deleteCardNumber(cardId: string, numberId: string): Promise<boolean> {
  const { data } = await apiClient.delete<boolean>(`${BASE}/${cardId}/numbers/${numberId}`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function getCardStatements(id: string): Promise<CardStatementDto[]> {
  const { data } = await apiClient.get<CardStatementDto[]>(`${BASE}/${id}/statements`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function getCardInstallmentPlans(id: string): Promise<InstallmentPlanDto[]> {
  const { data } = await apiClient.get<InstallmentPlanDto[]>(`${BASE}/${id}/installment-plans`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function getCardAvailableLimit(id: string): Promise<CardAvailableLimitDto> {
  const { data } = await apiClient.get<CardAvailableLimitDto>(`${BASE}/${id}/available-limit`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function setCardTags(id: string, body: SetEntityTagsRequest): Promise<void> {
  await apiClient.put(`${BASE}/${id}/tags`, body)
}
