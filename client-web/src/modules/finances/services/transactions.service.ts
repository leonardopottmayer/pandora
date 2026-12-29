import { withNumbers } from '@/lib/api/numbers'
import { NUMBER_FIELDS } from '../models'
import { apiClient } from '@/lib/api/client'
import type {
  LinkTransactionToRecurrenceResult,
  CreateTransactionRequest,
  CreateTransferRequest,
  SetEntityTagsRequest,
  TransactionDto,
  TransactionFilters,
  UpdateTransactionRequest,
  VoidTransactionRequest,
} from '../models'

const BASE = '/api/v1.0/finances/transactions'

export async function getTransaction(id: string): Promise<TransactionDto> {
  const { data } = await apiClient.get<TransactionDto>(`${BASE}/${id}`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function listTransactions(filters: TransactionFilters = {}): Promise<TransactionDto[]> {
  const { data } = await apiClient.get<TransactionDto[]>(BASE, {
    params: {
      accountId: filters.accountId,
      from: filters.from,
      to: filters.to,
      kind: filters.kind,
      status: filters.status,
      systemCategoryId: filters.systemCategoryId,
      userCategoryId: filters.userCategoryId,
      text: filters.text,
      origin: filters.origin,
      tags: filters.tags,
      collections: filters.collections,
      skip: filters.skip,
      take: filters.take,
    },
  })
  return withNumbers(data, NUMBER_FIELDS)
}

/** The most the API returns per request; asking for more gets its default of 50. */
export const PAGE_SIZE = 200

/** Every page of a list, asked for until one comes back short. */
export async function fetchAllPages<T>(fetchPage: (skip: number, take: number) => Promise<T[]>): Promise<T[]> {
  const all: T[] = []
  for (;;) {
    const page = await fetchPage(all.length, PAGE_SIZE)
    all.push(...page)
    if (page.length < PAGE_SIZE) return all
  }
}

/** Every transaction matching the filters, whatever their number; pair it with a period. */
export function listAllTransactions(filters: Omit<TransactionFilters, 'skip' | 'take'>): Promise<TransactionDto[]> {
  return fetchAllPages((skip, take) => listTransactions({ ...filters, skip, take }))
}

/** Creates a transaction entry. May return N transactions when `installments > 1`. */
export async function createTransaction(
  body: CreateTransactionRequest,
): Promise<TransactionDto | TransactionDto[]> {
  const { data } = await apiClient.post<TransactionDto | TransactionDto[]>(BASE, body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function createTransfer(body: CreateTransferRequest): Promise<TransactionDto[]> {
  const { data } = await apiClient.post<TransactionDto[]>(`${BASE}/transfer`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function updateTransaction(
  id: string,
  body: UpdateTransactionRequest,
): Promise<TransactionDto> {
  const { data } = await apiClient.put<TransactionDto>(`${BASE}/${id}`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function postTransaction(id: string): Promise<TransactionDto> {
  const { data } = await apiClient.post<TransactionDto>(`${BASE}/${id}/post`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function voidTransaction(
  id: string,
  body?: VoidTransactionRequest,
): Promise<TransactionDto> {
  const { data } = await apiClient.post<TransactionDto>(`${BASE}/${id}/void`, body ?? {})
  return withNumbers(data, NUMBER_FIELDS)
}

export async function moveTransactionToStatement(id: string, statementId: string): Promise<TransactionDto> {
  const { data } = await apiClient.post<TransactionDto>(`${BASE}/${id}/move-to-statement`, { statementId })
  return withNumbers(data, NUMBER_FIELDS)
}

export async function linkTransactionToRecurrence(
  id: string,
  recurringTransactionId: string,
): Promise<LinkTransactionToRecurrenceResult> {
  const { data } = await apiClient.post<LinkTransactionToRecurrenceResult>(`${BASE}/${id}/link-recurrence`, { recurringTransactionId })
  return withNumbers(data, NUMBER_FIELDS)
}

export async function unvoidTransaction(id: string): Promise<TransactionDto> {
  const { data } = await apiClient.post<TransactionDto>(`${BASE}/${id}/unvoid`, {})
  return withNumbers(data, NUMBER_FIELDS)
}

export async function setTransactionTags(id: string, body: SetEntityTagsRequest): Promise<void> {
  await apiClient.put(`${BASE}/${id}/tags`, body)
}
