import { describe, it, expect, vi, beforeEach } from 'vitest'
import { renderHook } from '@testing-library/react'
import { createHookWrapper } from '@/test/utils'
import { financeKeys } from './queryKeys'
import {
  useAddCollectionTransactions,
  useCreateCollection,
  useDeleteCollection,
  useRemoveCollectionTransactions,
  useSetTransactionCollections,
  useUpdateCollection,
} from './useCollections'

vi.mock('../services/collections.service')

beforeEach(() => vi.clearAllMocks())

describe('collection mutations refresh the ledger, where collections and filtered lists live', () => {
  it.each([
    ['useCreateCollection', () => useCreateCollection()],
    ['useUpdateCollection', () => useUpdateCollection()],
    ['useDeleteCollection', () => useDeleteCollection()],
    ['useAddCollectionTransactions', () => useAddCollectionTransactions()],
    ['useRemoveCollectionTransactions', () => useRemoveCollectionTransactions()],
    ['useSetTransactionCollections', () => useSetTransactionCollections('x1')],
  ])('%s', async (_, hook) => {
    const { client, wrapper } = createHookWrapper()
    const spy = vi.spyOn(client, 'invalidateQueries')
    const { result } = renderHook(hook as () => { mutateAsync: (v: never) => Promise<unknown> }, { wrapper })
    await result.current.mutateAsync({} as never)
    expect(spy).toHaveBeenCalledWith({ queryKey: financeKeys.transactions() })
    expect(financeKeys.collection('c1').slice(0, 2)).toEqual(financeKeys.transactions())
  })
})
