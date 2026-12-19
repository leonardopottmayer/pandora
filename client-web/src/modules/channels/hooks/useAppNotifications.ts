import { useEffect } from 'react'
import { useInfiniteQuery, useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import { subscribeEvents, type ServerEvent } from '@/lib/eventStream'
import { channelsKeys } from './queryKeys'
import type { AppNotification, AppNotificationPage } from '../models'
import * as service from '../services/appNotifications.service'

const LATEST = 20
const HISTORY_PAGE = 50

/** The bell: the latest notifications and the unread count. */
export function useLatestAppNotifications() {
  return useQuery({
    queryKey: channelsKeys.appNotificationsLatest(),
    queryFn: () => service.listAppNotifications({ take: LATEST }),
  })
}

/** Every notification, newest first, a page at a time. */
export function useAppNotificationHistory() {
  return useInfiniteQuery({
    queryKey: channelsKeys.appNotificationsHistory(),
    queryFn: ({ pageParam }) => service.listAppNotifications({ before: pageParam, take: HISTORY_PAGE }),
    initialPageParam: undefined as string | undefined,
    getNextPageParam: (last) =>
      last.items.length < HISTORY_PAGE ? undefined : last.items[last.items.length - 1].createdAt,
  })
}

type ChangedData = { notification: AppNotification; unread: number }
type ReadData = { ids: string[] | null; unread: number }
type DeletedData = { id: string; unread: number }

/** Applies a message of the stream to the bell's page; the history is refetched when next shown. */
export function applyAppNotificationEvent(queryClient: QueryClient, event: ServerEvent) {
  if (!event.type.startsWith('notifications.')) return
  queryClient.setQueryData<AppNotificationPage>(channelsKeys.appNotificationsLatest(), (page) => {
    if (!page) return page
    if (event.type === 'notifications.changed') {
      const { notification, unread } = event.data as ChangedData
      const exists = page.items.some((n) => n.id === notification.id)
      const items = exists
        ? page.items.map((n) => (n.id === notification.id ? notification : n))
        : [notification, ...page.items].slice(0, LATEST)
      return { items, unread }
    }
    if (event.type === 'notifications.read') {
      const { ids, unread } = event.data as ReadData
      return { items: page.items.map((n) => (ids === null || ids.includes(n.id) ? { ...n, read: true } : n)), unread }
    }
    if (event.type === 'notifications.deleted') {
      const { id, unread } = event.data as DeletedData
      return { items: page.items.filter((n) => n.id !== id), unread }
    }
    return page
  })
  void queryClient.invalidateQueries({ queryKey: channelsKeys.appNotificationsHistory() })
}

/** Keeps the bell current while mounted: the event stream, and a refetch after a dropped connection. */
export function useAppNotificationEvents() {
  const queryClient = useQueryClient()
  useEffect(
    () =>
      subscribeEvents(
        (event) => applyAppNotificationEvent(queryClient, event),
        () => void queryClient.invalidateQueries({ queryKey: channelsKeys.appNotifications() }),
      ),
    [queryClient],
  )
}

/**
 * The latest state of a process (`career.import:{id}`) for the screen that started it, live while the bell is
 * mounted (always, once signed in).
 */
export function useProcess(processKey: string | null | undefined): AppNotification | null {
  // ponytail: looks only in the bell's latest page; a process older than that reads as null (the screen
  // still has its own record). Add a by-key endpoint if a screen needs older ones.
  const { data } = useLatestAppNotifications()
  return data?.items.find((n) => n.processKey === processKey) ?? null
}

function useAppNotificationsMutation<TArgs>(mutationFn: (args: TArgs) => Promise<number>) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: channelsKeys.appNotifications() }),
  })
}

export function useMarkAppNotificationsRead() {
  return useAppNotificationsMutation((ids: string[]) => service.markAppNotificationsRead(ids))
}

export function useMarkAllAppNotificationsRead() {
  return useAppNotificationsMutation(() => service.markAllAppNotificationsRead())
}

export function useDeleteAppNotification() {
  return useAppNotificationsMutation((id: string) => service.deleteAppNotification(id))
}
