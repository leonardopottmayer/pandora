import { useQuery } from '@tanstack/react-query'
import { noteKeys } from './queryKeys'
import { loadAntIcons, loadFaIcons } from '../lib/iconPacks'
import type { FaPack } from '../lib/pageIcon'

const forever = { staleTime: Infinity, gcTime: Infinity, retry: false } as const

export function useAntIcons(enabled = true) {
  return useQuery({ queryKey: noteKeys.iconPack('ant'), queryFn: loadAntIcons, enabled, ...forever }).data
}

export function useFaIcons(pack: FaPack | null, enabled = true) {
  return useQuery({
    queryKey: noteKeys.iconPack(pack ?? 'none'),
    queryFn: () => loadFaIcons(pack!),
    enabled: enabled && pack !== null,
    ...forever,
  }).data
}
