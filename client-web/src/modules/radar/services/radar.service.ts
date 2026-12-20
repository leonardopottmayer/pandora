import { apiClient } from '@/lib/api/client'
import type {
  FeedItemDto, FeedQuery, FollowSourceRequest, MarkItemRequest, PluginDto, RadarDto, RadarRequest, ResolvedSourceDto, SourceDto,
  Delivery, ImportResultDto, TopicDto, TopicRequest, UpdateSourceRequest,
} from '../models'

const BASE = '/api/v1.0/radar'

export async function listPlugins(): Promise<PluginDto[]> {
  return (await apiClient.get<PluginDto[]>(`${BASE}/plugins`)).data
}

export async function listRadars(): Promise<RadarDto[]> {
  return (await apiClient.get<RadarDto[]>(`${BASE}/radars`)).data
}

export async function createRadar(body: RadarRequest): Promise<RadarDto> {
  return (await apiClient.post<RadarDto>(`${BASE}/radars`, body)).data
}

export async function updateRadar(id: string, body: RadarRequest): Promise<RadarDto> {
  return (await apiClient.put<RadarDto>(`${BASE}/radars/${id}`, body)).data
}

export async function deleteRadar(id: string): Promise<void> {
  await apiClient.delete(`${BASE}/radars/${id}`)
}

/** The digest the radar would send now, without sending it. */
export async function previewDigest(id: string): Promise<FeedItemDto[]> {
  return (await apiClient.post<FeedItemDto[]>(`${BASE}/radars/${id}/digest/preview`)).data
}

export async function listSources(radarId?: string): Promise<SourceDto[]> {
  return (await apiClient.get<SourceDto[]>(`${BASE}/sources`, { params: { radarId } })).data
}

/** `plugin` null lets the server guess it from the first value. */
export async function resolveSource(plugin: string | null, values: Record<string, string>): Promise<ResolvedSourceDto> {
  return (await apiClient.post<ResolvedSourceDto>(`${BASE}/sources/resolve`, { plugin, values })).data
}

export async function followSource(body: FollowSourceRequest): Promise<SourceDto> {
  return (await apiClient.post<SourceDto>(`${BASE}/sources`, body)).data
}

export async function updateSource(id: string, body: UpdateSourceRequest): Promise<SourceDto> {
  return (await apiClient.put<SourceDto>(`${BASE}/sources/${id}`, body)).data
}

export async function unfollowSource(id: string): Promise<void> {
  await apiClient.delete(`${BASE}/sources/${id}`)
}

/** Fetches now; answers how many items came in. */
export async function fetchSource(id: string): Promise<number> {
  return (await apiClient.post<number>(`${BASE}/sources/${id}/fetch`)).data
}

export async function listItems(query: FeedQuery): Promise<FeedItemDto[]> {
  return (await apiClient.get<FeedItemDto[]>(`${BASE}/items`, { params: query })).data
}

export async function markItem(id: string, body: MarkItemRequest): Promise<FeedItemDto> {
  return (await apiClient.patch<FeedItemDto>(`${BASE}/items/${id}`, body)).data
}

export async function listTopics(radarId?: string): Promise<TopicDto[]> {
  return (await apiClient.get<TopicDto[]>(`${BASE}/topics`, { params: { radarId } })).data
}

export async function createTopic(body: TopicRequest): Promise<TopicDto> {
  return (await apiClient.post<TopicDto>(`${BASE}/topics`, body)).data
}

export async function updateTopic(id: string, body: TopicRequest): Promise<TopicDto> {
  return (await apiClient.put<TopicDto>(`${BASE}/topics/${id}`, body)).data
}

export async function deleteTopic(id: string): Promise<void> {
  await apiClient.delete(`${BASE}/topics/${id}`)
}

export async function saveToNotes(id: string): Promise<{ pageId: string; title: string }> {
  return (await apiClient.post<{ pageId: string; title: string }>(`${BASE}/items/${id}/notes`)).data
}

export async function importYouTube(radarId: string, accountId: string, delivery: Delivery): Promise<ImportResultDto> {
  return (await apiClient.post<ImportResultDto>(`${BASE}/radars/${radarId}/import/youtube`, { accountId, delivery })).data
}
