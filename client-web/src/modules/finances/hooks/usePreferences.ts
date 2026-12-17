import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { financeKeys } from './queryKeys'
import * as preferencesService from '../services/preferences.service'

export function useFinancesPreferences() {
  return useQuery({ queryKey: financeKeys.preferences(), queryFn: preferencesService.getPreferences })
}

export function useSaveFinancesPreferences() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: preferencesService.savePreferences,
    onSuccess: (saved) => queryClient.setQueryData(financeKeys.preferences(), saved),
  })
}
