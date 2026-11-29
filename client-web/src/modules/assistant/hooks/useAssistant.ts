import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { assistantKeys } from './queryKeys'
import { integrationsKeys } from '@/modules/integrations/hooks/queryKeys'
import * as assistantService from '../services/assistant.service'
import type { AssistantProfile, AssistantStreamEvent } from '../models'

export function useAssistantProfile() {
  return useQuery({
    queryKey: assistantKeys.profile(),
    queryFn: () => assistantService.getProfile(),
  })
}

export function useAssistantUsage() {
  return useQuery({
    queryKey: assistantKeys.usage(),
    queryFn: () => assistantService.getUsage(),
  })
}

export function useAssistantVoices() {
  return useQuery({
    queryKey: assistantKeys.voices(),
    queryFn: () => assistantService.listVoices(),
    staleTime: Infinity,
  })
}

export function useSpeak() {
  return useMutation({
    mutationFn: ({ text, voice }: { text: string; voice?: string | null }) => assistantService.speak(text, voice),
  })
}

export function useAssistantProviders() {
  return useQuery({
    queryKey: assistantKeys.providers(),
    queryFn: () => assistantService.listProviders(),
  })
}

export function useSaveAssistantProfile() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (profile: AssistantProfile) => assistantService.saveProfile(profile),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: assistantKeys.all })
      // The connections screen shows which key the assistant uses.
      queryClient.invalidateQueries({ queryKey: integrationsKeys.accounts() })
    },
  })
}

export function useTestProvider() {
  return useMutation({
    mutationFn: ({ provider, accountId, model }: { provider: string; accountId: string | null; model?: string }) =>
      assistantService.testProvider(provider, accountId, model),
  })
}

export function useInvocations(limit = 50) {
  return useQuery({
    queryKey: assistantKeys.invocations(),
    queryFn: () => assistantService.listInvocations(limit),
  })
}

export function useInterpret() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({
      text,
      conversationId,
      onEvent,
    }: {
      text: string
      conversationId?: string
      onEvent: (event: AssistantStreamEvent) => void
    }) => assistantService.interpretStream(text, conversationId, onEvent),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: assistantKeys.invocations() })
    },
  })
}

export function useInterpretAudio() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ audio, conversationId }: { audio: Blob; conversationId?: string }) =>
      assistantService.interpretAudio(audio, conversationId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: assistantKeys.invocations() })
    },
  })
}

export function useConfirmInvocation() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => assistantService.confirmInvocation(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: assistantKeys.invocations() })
    },
  })
}

export function useCancelInvocation() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => assistantService.cancelInvocation(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: assistantKeys.invocations() })
    },
  })
}
