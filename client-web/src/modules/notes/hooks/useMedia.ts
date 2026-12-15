import { useMemo } from 'react'
import { useMutation, useQuery } from '@tanstack/react-query'
import { noteKeys } from './queryKeys'
import * as mediaService from '../services/media.service'
import type { MediaItemDto } from '../models'

/**
 * One item's bytes as an object URL, for the library's thumbnails and preview. Same cache entry as
 * the images a page embeds, so an image seen in a note is not fetched again here, nor the reverse.
 */
export function useMediaBlobUrl(path: string | null) {
  return useQuery({
    queryKey: noteKeys.mediaBlob(path ?? ''),
    queryFn: async () => URL.createObjectURL(await mediaService.fetchMediaBlob(path!)),
    enabled: !!path,
    staleTime: Infinity,
    gcTime: Infinity,
    retry: false,
  })
}

/** The items behind some ids, as a map — for a page drawing the files it links to. */
export function useMediaLookup(ids: string[]): ReadonlyMap<string, MediaItemDto> {
  const sorted = [...ids].sort()
  const { data } = useQuery({
    queryKey: [...noteKeys.media(), 'lookup', ...sorted],
    queryFn: () => mediaService.lookupMedia(sorted),
    enabled: sorted.length > 0,
    staleTime: 60_000,
  })
  return useMemo(() => new Map((data ?? []).map((item) => [item.id, item])), [data])
}

export function useUploadMedia() {
  return useMutation({ mutationFn: (file: File) => mediaService.uploadMedia(file) })
}
