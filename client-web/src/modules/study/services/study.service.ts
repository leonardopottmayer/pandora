import { apiClient } from '@/lib/api/client'
import type {
  AnswerDto, CardDto, CardKind, GenerateCardsDto, CardRequest, CardStatus, CardSourceDto, CatalogDto, CheckAnswerDto, Rating, StudySettingsDto, TodayDto, TopicDto, TopicRequest,
  TopicSourceDto, TopicSuggestionDto } from '../models'

const BASE = '/api/v1.0/study'

export async function getCatalog(): Promise<CatalogDto> {
  return (await apiClient.get<CatalogDto>(`${BASE}/catalog`)).data
}

export async function getToday(topicId?: string): Promise<TodayDto> {
  return (await apiClient.get<TodayDto>(`${BASE}/today`, { params: { topicId } })).data
}

export async function getSettings(): Promise<StudySettingsDto> {
  return (await apiClient.get<StudySettingsDto>(`${BASE}/settings`)).data
}

export async function updateSettings(body: StudySettingsDto): Promise<StudySettingsDto> {
  return (await apiClient.put<StudySettingsDto>(`${BASE}/settings`, body)).data
}

export async function listTopics(): Promise<TopicDto[]> {
  return (await apiClient.get<TopicDto[]>(`${BASE}/topics`)).data
}

export async function createTopic(body: Partial<TopicRequest> & { name: string }): Promise<TopicDto> {
  return (await apiClient.post<TopicDto>(`${BASE}/topics`, body)).data
}

export async function updateTopic(id: string, body: TopicRequest): Promise<TopicDto> {
  return (await apiClient.put<TopicDto>(`${BASE}/topics/${id}`, body)).data
}

export async function setTopicArchived(id: string, archived: boolean): Promise<void> {
  await apiClient.post(`${BASE}/topics/${id}/${archived ? 'archive' : 'unarchive'}`)
}

export async function deleteTopic(id: string): Promise<void> {
  await apiClient.delete(`${BASE}/topics/${id}`)
}

export async function listSources(topicId: string): Promise<TopicSourceDto[]> {
  return (await apiClient.get<TopicSourceDto[]>(`${BASE}/topics/${topicId}/sources`)).data
}

export async function suggestTopics(parentId: string | null): Promise<TopicSuggestionDto[]> {
  return (await apiClient.post<TopicSuggestionDto[]>(`${BASE}/topics/suggestions`, { parentId })).data
}

export async function writeStarterPage(topicId: string, folderId: string | null): Promise<TopicSourceDto> {
  return (await apiClient.post<TopicSourceDto>(`${BASE}/topics/${topicId}/starter-page`, { folderId })).data
}

export async function addSource(topicId: string, body: { kind: 'folder' | 'page'; notesId: string; includeChildren: boolean }): Promise<TopicSourceDto> {
  return (await apiClient.post<TopicSourceDto>(`${BASE}/topics/${topicId}/sources`, body)).data
}

export async function removeSource(topicId: string, sourceId: string): Promise<void> {
  await apiClient.delete(`${BASE}/topics/${topicId}/sources/${sourceId}`)
}

export async function listCards(topicId: string): Promise<CardDto[]> {
  return (await apiClient.get<CardDto[]>(`${BASE}/topics/${topicId}/cards`)).data
}

export async function createCard(topicId: string, body: CardRequest & { kind: CardKind }): Promise<CardDto> {
  return (await apiClient.post<CardDto>(`${BASE}/topics/${topicId}/cards`, body)).data
}

export async function updateCard(id: string, body: CardRequest): Promise<CardDto> {
  return (await apiClient.put<CardDto>(`${BASE}/cards/${id}`, body)).data
}

export async function setCardStatus(id: string, status: CardStatus): Promise<CardDto> {
  return (await apiClient.post<CardDto>(`${BASE}/cards/${id}/status`, { status })).data
}

export async function deleteCard(id: string): Promise<void> {
  await apiClient.delete(`${BASE}/cards/${id}`)
}

/** Grades an answer and reveals the card; nothing is stored. */
export async function checkAnswer(id: string, answer: string | null): Promise<CheckAnswerDto> {
  return (await apiClient.post<CheckAnswerDto>(`${BASE}/cards/${id}/check`, { answer })).data
}

export async function getCardSource(id: string): Promise<CardSourceDto> {
  return (await apiClient.get<CardSourceDto>(`${BASE}/cards/${id}/source`)).data
}

export async function answerCard(
  id: string,
  body: { rating: Rating; answer: string | null; suggestedRating: Rating | null; feedback: string | null; durationMs: number },
): Promise<AnswerDto> {
  return (await apiClient.post<AnswerDto>(`${BASE}/cards/${id}/reviews`, body)).data
}

export async function undoReview(reviewId: string): Promise<CardDto> {
  return (await apiClient.post<CardDto>(`${BASE}/reviews/${reviewId}/undo`)).data
}

/** Drafts cards from one source page with the user's Assistant. */
export async function generateCards(topicId: string, body: { pageId: string; kinds: CardKind[]; perPage: number }): Promise<GenerateCardsDto> {
  return (await apiClient.post<GenerateCardsDto>(`${BASE}/topics/${topicId}/generate`, body)).data
}

export async function acceptDrafts(topicId: string, cardIds: string[]): Promise<CardDto[]> {
  return (await apiClient.post<CardDto[]>(`${BASE}/topics/${topicId}/drafts/accept`, { cardIds })).data
}

export async function discardDrafts(topicId: string, cardIds: string[]): Promise<number> {
  return (await apiClient.post<number>(`${BASE}/topics/${topicId}/drafts/discard`, { cardIds })).data
}

export async function markPagesSeen(topicId: string, pageIds: string[]): Promise<number> {
  return (await apiClient.post<number>(`${BASE}/topics/${topicId}/pages/seen`, { pageIds })).data
}
