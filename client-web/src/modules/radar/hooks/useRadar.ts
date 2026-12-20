import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { radarKeys } from './queryKeys'
import type { Delivery, FeedItemDto, FeedQuery, FollowSourceRequest, MarkItemRequest, RadarRequest, TopicRequest, UpdateSourceRequest } from '../models'
import * as service from '../services/radar.service'

export const usePlugins = () => useQuery({ queryKey: radarKeys.plugins(), queryFn: service.listPlugins, staleTime: Infinity })
export const useRadars = () => useQuery({ queryKey: radarKeys.radars(), queryFn: service.listRadars })
export const useSources = (radarId?: string) =>
  useQuery({ queryKey: radarKeys.sources(radarId), queryFn: () => service.listSources(radarId), enabled: !!radarId })

export const useTopics = (radarId?: string) =>
  useQuery({ queryKey: radarKeys.topics(radarId), queryFn: () => service.listTopics(radarId), enabled: !!radarId })

export function useFeed(query: FeedQuery) {
  return useQuery({ queryKey: radarKeys.itemList(query), queryFn: () => service.listItems(query), placeholderData: keepPreviousData })
}

// Radars, sources and the feed derive from each other (a new source fills the feed), so a write refreshes all of it.
function useRadarMutation<V, R>(fn: (vars: V) => Promise<R>) {
  const queryClient = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => queryClient.invalidateQueries({ queryKey: radarKeys.all }) })
}

export const useCreateRadar = () => useRadarMutation((body: RadarRequest) => service.createRadar(body))
export const useUpdateRadar = () => useRadarMutation(({ id, body }: { id: string; body: RadarRequest }) => service.updateRadar(id, body))
export const useDeleteRadar = () => useRadarMutation((id: string) => service.deleteRadar(id))
export const useSaveToNotes = () => useRadarMutation((id: string) => service.saveToNotes(id))
export const useImportYouTube = () =>
  useRadarMutation(({ radarId, accountId, delivery }: { radarId: string; accountId: string; delivery: Delivery }) =>
    service.importYouTube(radarId, accountId, delivery))
export const useCreateTopic = () => useRadarMutation((body: TopicRequest) => service.createTopic(body))
export const useUpdateTopic = () => useRadarMutation(({ id, body }: { id: string; body: TopicRequest }) => service.updateTopic(id, body))
export const useDeleteTopic = () => useRadarMutation((id: string) => service.deleteTopic(id))
export const useFollowSource = () => useRadarMutation((body: FollowSourceRequest) => service.followSource(body))
export const useUpdateSource = () =>
  useRadarMutation(({ id, body }: { id: string; body: UpdateSourceRequest }) => service.updateSource(id, body))
export const useUnfollowSource = () => useRadarMutation((id: string) => service.unfollowSource(id))
export const useFetchSource = () => useRadarMutation((id: string) => service.fetchSource(id))
export const usePreviewDigest = () => useMutation({ mutationFn: (id: string) => service.previewDigest(id) })
export const useResolveSource = () =>
  useMutation({ mutationFn: ({ plugin, values }: { plugin: string | null; values: Record<string, string> }) => service.resolveSource(plugin, values) })

/** Marks change one card: it is patched in every cached list instead of refetching the feed. */
export function useMarkItem() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, body }: { id: string; body: MarkItemRequest }) => service.markItem(id, body),
    onSuccess: (item) =>
      queryClient.setQueriesData<FeedItemDto[]>({ queryKey: radarKeys.items() }, (list) => list?.map((i) => (i.id === item.id ? item : i))),
  })
}
