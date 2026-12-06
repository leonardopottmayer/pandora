import { apiClient } from '@/lib/api/client'
import type { ApiKey, ApiKeyInput, ApiKeyRequest, ApiKeyRequestStatus, ApiKeySecret, CreateApiKeyInput } from '../models'

const BASE = '/api/v1/identity/api-keys'

export async function listApiKeys(): Promise<ApiKey[]> {
  const { data } = await apiClient.get<ApiKey[]>(BASE)
  return data
}

/** The response carries the secret, once. */
export async function createApiKey(input: CreateApiKeyInput): Promise<ApiKeySecret> {
  const { data } = await apiClient.post<ApiKeySecret>(BASE, input)
  return data
}

export async function updateApiKey(id: string, input: ApiKeyInput): Promise<ApiKey> {
  const { data } = await apiClient.patch<ApiKey>(`${BASE}/${id}`, input)
  return data
}

/** A new secret; the old one stops working at once. */
export async function rotateApiKey(id: string): Promise<ApiKeySecret> {
  const { data } = await apiClient.post<ApiKeySecret>(`${BASE}/${id}/rotate`)
  return data
}

export async function revokeApiKey(id: string): Promise<void> {
  await apiClient.delete(`${BASE}/${id}`)
}

/** A page of the key's usage log, newest first; `before` is the last row's time of the previous page. */
export async function listApiKeyRequests(
  id: string,
  params: { status?: ApiKeyRequestStatus; before?: string; limit?: number },
): Promise<ApiKeyRequest[]> {
  const { data } = await apiClient.get<ApiKeyRequest[]>(`${BASE}/${id}/requests`, { params })
  return data
}
