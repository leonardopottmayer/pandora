import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { financeKeys } from './queryKeys'
import type { CollectionRequest } from '../models'
import * as collectionsService from '../services/collections.service'

export function useCollections() {
  return useQuery({
    queryKey: financeKeys.collectionList(),
    queryFn: collectionsService.listCollections,
  })
}

export function useCollection(id: string) {
  return useQuery({
    queryKey: financeKeys.collection(id),
    queryFn: () => collectionsService.getCollection(id),
    enabled: !!id,
  })
}

export function useTransactionCollections(transactionId: string) {
  return useQuery({
    queryKey: financeKeys.transactionCollections(transactionId),
    queryFn: () => collectionsService.getTransactionCollections(transactionId),
    enabled: !!transactionId,
  })
}

/** Refreshes the collections and the transaction lists, which may be filtered by one. */
function useInvalidateCollections() {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries({ queryKey: financeKeys.transactions() })
}

export function useCreateCollection() {
  const invalidate = useInvalidateCollections()
  return useMutation({
    mutationFn: (body: CollectionRequest) => collectionsService.createCollection(body),
    onSuccess: invalidate,
  })
}

export function useUpdateCollection() {
  const invalidate = useInvalidateCollections()
  return useMutation({
    mutationFn: ({ id, body }: { id: string; body: CollectionRequest }) => collectionsService.updateCollection(id, body),
    onSuccess: invalidate,
  })
}

export function useDeleteCollection() {
  const invalidate = useInvalidateCollections()
  return useMutation({
    mutationFn: (id: string) => collectionsService.deleteCollection(id),
    onSuccess: invalidate,
  })
}

export function useAddCollectionTransactions() {
  const invalidate = useInvalidateCollections()
  return useMutation({
    mutationFn: ({ id, transactionIds }: { id: string; transactionIds: string[] }) =>
      collectionsService.addCollectionTransactions(id, transactionIds),
    onSuccess: invalidate,
  })
}

export function useRemoveCollectionTransactions() {
  const invalidate = useInvalidateCollections()
  return useMutation({
    mutationFn: ({ id, transactionIds }: { id: string; transactionIds: string[] }) =>
      collectionsService.removeCollectionTransactions(id, transactionIds),
    onSuccess: invalidate,
  })
}

/** Replaces the collections one transaction is in. */
export function useSetTransactionCollections(transactionId: string) {
  const invalidate = useInvalidateCollections()
  return useMutation({
    mutationFn: (collectionIds: string[]) => collectionsService.setTransactionCollections(transactionId, collectionIds),
    onSuccess: invalidate,
  })
}
