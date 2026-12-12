import { withNumbers } from '@/lib/api/numbers'
import { NUMBER_FIELDS } from '../models'
import { apiClient } from '@/lib/api/client'
import type {
  CreateRecurringTransactionRequest,
  GeneratedOccurrenceDto,
  GenerateRecurringTransactionOccurrenceRequest,
  RecurringTransactionDto,
  UpdateRecurringTransactionRequest,
} from '../models'

const BASE = '/api/v1.0/finances/recurring-transactions'

export async function listRecurringTransactions(): Promise<RecurringTransactionDto[]> {
  const { data } = await apiClient.get<RecurringTransactionDto[]>(BASE)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function getRecurringTransaction(id: string): Promise<RecurringTransactionDto> {
  const { data } = await apiClient.get<RecurringTransactionDto>(`${BASE}/${id}`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function createRecurringTransaction(
  body: CreateRecurringTransactionRequest,
): Promise<RecurringTransactionDto> {
  const { data } = await apiClient.post<RecurringTransactionDto>(BASE, body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function updateRecurringTransaction(
  id: string,
  body: UpdateRecurringTransactionRequest,
): Promise<RecurringTransactionDto> {
  const { data } = await apiClient.put<RecurringTransactionDto>(`${BASE}/${id}`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function deleteRecurringTransaction(id: string): Promise<void> {
  await apiClient.delete(`${BASE}/${id}`)
}

export async function pauseRecurringTransaction(id: string): Promise<RecurringTransactionDto> {
  const { data } = await apiClient.post<RecurringTransactionDto>(`${BASE}/${id}/pause`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function resumeRecurringTransaction(id: string): Promise<RecurringTransactionDto> {
  const { data } = await apiClient.post<RecurringTransactionDto>(`${BASE}/${id}/resume`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function generateRecurringTransactionOccurrence(
  id: string,
  body: GenerateRecurringTransactionOccurrenceRequest,
): Promise<GeneratedOccurrenceDto> {
  const { data } = await apiClient.post<GeneratedOccurrenceDto>(`${BASE}/${id}/generate`, body)
  return withNumbers(data, NUMBER_FIELDS)
}
