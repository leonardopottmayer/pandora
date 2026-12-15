import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { fetchBlob } from '@/lib/api/blob'
import { filesKeys } from './useFiles'
import * as library from '../services/library.service'
import type { LibraryCriteria, LibraryFileChange } from '../models'

export const libraryKeys = {
  all: [...filesKeys.all, 'library'] as const,
  tree: () => [...libraryKeys.all, 'tree'] as const,
  files: (criteria: LibraryCriteria) => [...libraryKeys.all, 'files', criteria] as const,
  file: (id: string) => [...libraryKeys.all, 'file', id] as const,
  tags: () => [...libraryKeys.all, 'tags'] as const,
  // Outside `all`: a file's bytes never change, so a library change must not fetch them again.
  blob: (path: string) => [...filesKeys.all, 'library-blob', path] as const,
}

export const useLibraryTree = () => useQuery({ queryKey: libraryKeys.tree(), queryFn: library.getTree })
export const useLibraryTags = () => useQuery({ queryKey: libraryKeys.tags(), queryFn: library.listTags })

export function useLibraryFiles(criteria: LibraryCriteria) {
  return useInfiniteQuery({
    queryKey: libraryKeys.files(criteria),
    queryFn: ({ pageParam }) => library.listFiles(criteria, pageParam),
    initialPageParam: 0,
    getNextPageParam: (last, all) => (last.hasMore ? all.reduce((n, p) => n + p.items.length, 0) : undefined),
  })
}

export function useLibraryFile(id: string | null) {
  return useQuery({ queryKey: libraryKeys.file(id ?? ''), queryFn: () => library.getFile(id!), enabled: !!id })
}

/** An authenticated image as an object URL (the API needs the Bearer token, a plain `<img src>` gets 401). */
export function useLibraryBlobUrl(path: string | null) {
  return useQuery({
    queryKey: libraryKeys.blob(path ?? ''),
    queryFn: async () => URL.createObjectURL(await fetchBlob(path!)),
    enabled: !!path,
    staleTime: Infinity,
    retry: false,
  })
}

/** Every library change refreshes the whole library: counts, lists and the open file move together. */
function useLibraryMutation<T, R>(fn: (arg: T) => Promise<R>) {
  const queryClient = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => queryClient.invalidateQueries({ queryKey: libraryKeys.all }) })
}

export const useUploadLibraryFile = () => useLibraryMutation((a: { file: File; folderId: string | null }) => library.upload(a.file, a.folderId))
export const useChangeLibraryFile = () => useLibraryMutation((a: { id: string } & LibraryFileChange) => library.changeFile(a.id, a))
export const useDeleteLibraryFile = () => useLibraryMutation(library.deleteFile)
export const useCreateLibraryFolder = () => useLibraryMutation((a: { name: string; parentId: string | null }) => library.createFolder(a.name, a.parentId))
export const useChangeLibraryFolder = () =>
  useLibraryMutation((a: { id: string; name?: string; parentId?: string | null }) => library.changeFolder(a.id, a))
export const useDeleteLibraryFolder = () => useLibraryMutation(library.deleteFolder)
export const useCreateLibraryTag = () => useLibraryMutation(library.createTag)
