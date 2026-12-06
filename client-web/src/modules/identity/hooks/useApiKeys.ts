import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import * as apiKeysService from '../services/apiKeys.service'
import type { ApiKeyInput, ApiKeyRequestStatus, CreateApiKeyInput } from '../models'

// Query keys of the keys screen. `devices` is the same key the Files screens use for the paired devices.
export const identityKeys = {
  all: ['identity'] as const,
  devices: () => [...identityKeys.all, 'devices'] as const,
  apiKeys: () => [...identityKeys.all, 'api-keys'] as const,
  apiKeyRequests: (id: string, status: ApiKeyRequestStatus | undefined) =>
    [...identityKeys.apiKeys(), 'requests', id, status ?? 'all'] as const,
}

const REQUESTS_PAGE = 50

export function useApiKeys() {
  return useQuery({ queryKey: identityKeys.apiKeys(), queryFn: apiKeysService.listApiKeys })
}

export function useCreateApiKey() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CreateApiKeyInput) => apiKeysService.createApiKey(input),
    onSuccess: () => client.invalidateQueries({ queryKey: identityKeys.apiKeys() }),
  })
}

export function useUpdateApiKey() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, input }: { id: string; input: ApiKeyInput }) => apiKeysService.updateApiKey(id, input),
    onSuccess: () => client.invalidateQueries({ queryKey: identityKeys.apiKeys() }),
  })
}

export function useRotateApiKey() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => apiKeysService.rotateApiKey(id),
    onSuccess: () => client.invalidateQueries({ queryKey: identityKeys.apiKeys() }),
  })
}

/** Revoking a computer's key revokes the computer too. */
export function useRevokeApiKey() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => apiKeysService.revokeApiKey(id),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: identityKeys.apiKeys() })
      void client.invalidateQueries({ queryKey: identityKeys.devices() })
    },
  })
}

/** The usage log, a page at a time; the next page starts before the last row shown. */
export function useApiKeyRequests(id: string | null, status: ApiKeyRequestStatus | undefined) {
  return useInfiniteQuery({
    queryKey: identityKeys.apiKeyRequests(id ?? '', status),
    queryFn: ({ pageParam }) => apiKeysService.listApiKeyRequests(id!, { status, before: pageParam, limit: REQUESTS_PAGE }),
    initialPageParam: undefined as string | undefined,
    getNextPageParam: (page) => (page.length < REQUESTS_PAGE ? undefined : page[page.length - 1].occurredAt),
    enabled: id !== null,
  })
}
