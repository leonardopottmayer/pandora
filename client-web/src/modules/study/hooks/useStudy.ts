import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { studyKeys } from './queryKeys'
import type { CardKind, CardRequest, CardStatus, StudySettingsDto, TopicRequest } from '../models'
import * as service from '../services/study.service'

export const useStudyCatalog = () => useQuery({ queryKey: studyKeys.catalog(), queryFn: service.getCatalog, staleTime: Infinity })

export const useStudyToday = (topicId?: string) =>
  useQuery({ queryKey: studyKeys.today(topicId), queryFn: () => service.getToday(topicId) })

export const useCardSource = (cardId: string) =>
  useQuery({ queryKey: studyKeys.cardSource(cardId), queryFn: () => service.getCardSource(cardId), retry: false })

export const useStudySettings = () => useQuery({ queryKey: studyKeys.settings(), queryFn: service.getSettings })

export const useStudyTopics = () => useQuery({ queryKey: studyKeys.topics(), queryFn: service.listTopics })

export const useTopicSources = (topicId: string) =>
  useQuery({ queryKey: studyKeys.sources(topicId), queryFn: () => service.listSources(topicId) })

export const useTopicCards = (topicId: string) =>
  useQuery({ queryKey: studyKeys.cards(topicId), queryFn: () => service.listCards(topicId) })

// Topics, cards and Today are all counts of each other, so every write refreshes the module.
function useStudyMutation<V, R>(fn: (vars: V) => Promise<R>) {
  const queryClient = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => queryClient.invalidateQueries({ queryKey: studyKeys.all }) })
}

// The settings screen keeps the cache itself (it writes each change first), so no refetch here.
export const useUpdateStudySettings = () => useMutation({ mutationFn: (body: StudySettingsDto) => service.updateSettings(body) })
export const useCreateTopic = () => useStudyMutation((body: Partial<TopicRequest> & { name: string }) => service.createTopic(body))
export const useUpdateTopic = () => useStudyMutation(({ id, body }: { id: string; body: TopicRequest }) => service.updateTopic(id, body))
export const useSetTopicArchived = () =>
  useStudyMutation(({ id, archived }: { id: string; archived: boolean }) => service.setTopicArchived(id, archived))
export const useDeleteTopic = () => useStudyMutation((id: string) => service.deleteTopic(id))
// Suggesting creates nothing, so there is nothing to refresh.
export const useSuggestTopics = () => useMutation({ mutationFn: (parentId: string | null) => service.suggestTopics(parentId) })
export const useWriteStarterPage = () =>
  useStudyMutation(({ topicId, folderId }: { topicId: string; folderId: string | null }) => service.writeStarterPage(topicId, folderId))
export const useAddSource = () =>
  useStudyMutation(({ topicId, body }: { topicId: string; body: Parameters<typeof service.addSource>[1] }) => service.addSource(topicId, body))
export const useRemoveSource = () =>
  useStudyMutation(({ topicId, sourceId }: { topicId: string; sourceId: string }) => service.removeSource(topicId, sourceId))
export const useCreateCard = () =>
  useStudyMutation(({ topicId, body }: { topicId: string; body: CardRequest & { kind: CardKind } }) => service.createCard(topicId, body))
export const useUpdateCard = () => useStudyMutation(({ id, body }: { id: string; body: CardRequest }) => service.updateCard(id, body))
export const useSetCardStatus = () =>
  useStudyMutation(({ id, status }: { id: string; status: CardStatus }) => service.setCardStatus(id, status))
export const useDeleteCard = () => useStudyMutation((id: string) => service.deleteCard(id))
export const useGenerateCards = () =>
  useStudyMutation(({ topicId, body }: { topicId: string; body: Parameters<typeof service.generateCards>[1] }) =>
    service.generateCards(topicId, body))
export const useAcceptDrafts = () =>
  useStudyMutation(({ topicId, cardIds }: { topicId: string; cardIds: string[] }) => service.acceptDrafts(topicId, cardIds))
export const useDiscardDrafts = () =>
  useStudyMutation(({ topicId, cardIds }: { topicId: string; cardIds: string[] }) => service.discardDrafts(topicId, cardIds))
export const useMarkPagesSeen = () =>
  useStudyMutation(({ topicId, pageIds }: { topicId: string; pageIds: string[] }) => service.markPagesSeen(topicId, pageIds))
