import { withNumbers } from '@/lib/api/numbers'
import { NUMBER_FIELDS } from '../models'
import { apiClient } from '@/lib/api/client'
import type { CollectionDto, CollectionRequest } from '../models'

const BASE = '/api/v1.0/finances/collections'
const TRANSACTIONS = '/api/v1.0/finances/transactions'

export async function listCollections(): Promise<CollectionDto[]> {
  const { data } = await apiClient.get<CollectionDto[]>(BASE)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function getCollection(id: string): Promise<CollectionDto> {
  const { data } = await apiClient.get<CollectionDto>(`${BASE}/${id}`)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function createCollection(body: CollectionRequest): Promise<CollectionDto> {
  const { data } = await apiClient.post<CollectionDto>(BASE, body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function updateCollection(id: string, body: CollectionRequest): Promise<CollectionDto> {
  const { data } = await apiClient.put<CollectionDto>(`${BASE}/${id}`, body)
  return withNumbers(data, NUMBER_FIELDS)
}

export async function deleteCollection(id: string): Promise<void> {
  await apiClient.delete(`${BASE}/${id}`)
}

/** Returns how many were not in it yet. */
export async function addCollectionTransactions(id: string, transactionIds: string[]): Promise<number> {
  const { data } = await apiClient.post<number>(`${BASE}/${id}/transactions`, { transactionIds })
  return data
}

export async function removeCollectionTransactions(id: string, transactionIds: string[]): Promise<number> {
  const { data } = await apiClient.post<number>(`${BASE}/${id}/transactions/remove`, { transactionIds })
  return data
}

/** Ids of the collections one transaction is in. */
export async function getTransactionCollections(transactionId: string): Promise<string[]> {
  const { data } = await apiClient.get<string[]>(`${TRANSACTIONS}/${transactionId}/collections`)
  return data
}

export async function setTransactionCollections(transactionId: string, collectionIds: string[]): Promise<void> {
  await apiClient.put(`${TRANSACTIONS}/${transactionId}/collections`, { collectionIds })
}
