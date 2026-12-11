import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { financeKeys } from './queryKeys'
import type {
  CreateTransactionRequest,
  CreateTransferRequest,
  TransactionFilters,
  UpdateTransactionRequest,
  VoidTransactionRequest,
} from '../models'
import * as transactionsService from '../services/transactions.service'

export function useTransactions(filters: TransactionFilters = {}) {
  return useQuery({
    queryKey: financeKeys.transactionList(filters),
    queryFn: () => transactionsService.listTransactions(filters),
  })
}

/** Every transaction of a period, across as many pages as it takes. */
export function useAllTransactions(filters: Omit<TransactionFilters, 'skip' | 'take'>) {
  return useQuery({
    queryKey: financeKeys.transactionList({ ...filters, take: -1 }),
    queryFn: () => transactionsService.listAllTransactions(filters),
  })
}

/** Fetches a single transaction; disabled until an id is provided (e.g. a modal that's closed). */
export function useTransaction(id: string | null | undefined) {
  return useQuery({
    queryKey: financeKeys.transaction(id ?? ''),
    queryFn: () => transactionsService.getTransaction(id!),
    enabled: !!id,
  })
}

/**
 * Invalidates caches affected by a transaction mutation: the transaction list,
 * account balances, and card data (statements/limit).
 */
function useInvalidateTransactionEffects() {
  const queryClient = useQueryClient()
  return () => {
    queryClient.invalidateQueries({ queryKey: financeKeys.transactions() })
    queryClient.invalidateQueries({ queryKey: financeKeys.accounts() })
    queryClient.invalidateQueries({ queryKey: financeKeys.cards() })
    queryClient.invalidateQueries({ queryKey: financeKeys.statements() })
  }
}

export function useCreateTransaction() {
  const invalidate = useInvalidateTransactionEffects()
  return useMutation({
    mutationFn: (body: CreateTransactionRequest) => transactionsService.createTransaction(body),
    onSuccess: invalidate,
  })
}

export function useCreateTransfer() {
  const invalidate = useInvalidateTransactionEffects()
  return useMutation({
    mutationFn: (body: CreateTransferRequest) => transactionsService.createTransfer(body),
    onSuccess: invalidate,
  })
}

export function useUpdateTransaction() {
  const invalidate = useInvalidateTransactionEffects()
  return useMutation({
    mutationFn: ({ id, body }: { id: string; body: UpdateTransactionRequest }) =>
      transactionsService.updateTransaction(id, body),
    onSuccess: invalidate,
  })
}

export function usePostTransaction() {
  const invalidate = useInvalidateTransactionEffects()
  return useMutation({
    mutationFn: (id: string) => transactionsService.postTransaction(id),
    onSuccess: invalidate,
  })
}

export function useVoidTransaction() {
  const invalidate = useInvalidateTransactionEffects()
  return useMutation({
    mutationFn: ({ id, body }: { id: string; body?: VoidTransactionRequest }) =>
      transactionsService.voidTransaction(id, body),
    onSuccess: invalidate,
  })
}

export function useMoveTransactionToStatement() {
  const invalidate = useInvalidateTransactionEffects()
  return useMutation({
    mutationFn: ({ id, statementId }: { id: string; statementId: string }) =>
      transactionsService.moveTransactionToStatement(id, statementId),
    onSuccess: invalidate,
  })
}

export function useLinkTransactionToRecurrence() {
  const queryClient = useQueryClient()
  const invalidate = useInvalidateTransactionEffects()
  return useMutation({
    mutationFn: ({ id, recurringTransactionId }: { id: string; recurringTransactionId: string }) =>
      transactionsService.linkTransactionToRecurrence(id, recurringTransactionId),
    onSuccess: () => {
      invalidate()
      queryClient.invalidateQueries({ queryKey: financeKeys.pending() })
      queryClient.invalidateQueries({ queryKey: financeKeys.recurring() })
    },
  })
}

export function useUnvoidTransaction() {
  const invalidate = useInvalidateTransactionEffects()
  return useMutation({
    mutationFn: (id: string) => transactionsService.unvoidTransaction(id),
    onSuccess: invalidate,
  })
}
