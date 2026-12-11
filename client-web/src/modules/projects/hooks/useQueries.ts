import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { projectKeys } from './queryKeys'
import type { BulkEditRequest, QueryDto, SavedQueryRequest } from '../models'
import * as service from '../services/queries.service'

export function useSavedQueries(key: string) {
  return useQuery({ queryKey: projectKeys.savedQueries(key), queryFn: () => service.listSavedQueries(key) })
}

// Running, parsing and formatting read nothing back into the cache: plain mutations, the screen keeps the result.
export const useRunQuery = (key: string) => useMutation({ mutationFn: (query: QueryDto) => service.runQuery(key, { query }) })
export const useParseQuery = (key: string) => useMutation({ mutationFn: (text: string) => service.parseQuery(key, text) })
export const useFormatQuery = (key: string) => useMutation({ mutationFn: (query: QueryDto) => service.formatQuery(key, query) })

function useSavedQueryMutation<V, R = unknown>(key: string, fn: (vars: V) => Promise<R>) {
  const queryClient = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => queryClient.invalidateQueries({ queryKey: projectKeys.savedQueries(key) }) })
}

export const useCreateSavedQuery = (key: string) => useSavedQueryMutation(key, (body: SavedQueryRequest) => service.createSavedQuery(key, body))
export const useUpdateSavedQuery = (key: string) =>
  useSavedQueryMutation(key, ({ id, body }: { id: string; body: SavedQueryRequest }) => service.updateSavedQuery(key, id, body))
export const useDeleteSavedQuery = (key: string) => useSavedQueryMutation(key, (id: string) => service.deleteSavedQuery(key, id))

/** Bulk edit changes items everywhere: the whole module refreshes. */
export function useBulkEdit(key: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (body: BulkEditRequest) => service.bulkEdit(key, body),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: projectKeys.all }),
  })
}
