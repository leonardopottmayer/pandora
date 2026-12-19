import { apiClient } from '@/lib/api/client'
import type { AppNotificationPage } from '../models'

const BASE = '/api/v1.0/channels/app-notifications'

/** Newest first; `before` is the last loaded one's `createdAt`. */
export async function listAppNotifications(params: { before?: string; take?: number } = {}): Promise<AppNotificationPage> {
  const { data } = await apiClient.get<AppNotificationPage>(BASE, { params })
  return data
}

/** Answers the unread count left. */
export async function markAppNotificationsRead(ids: string[]): Promise<number> {
  const { data } = await apiClient.post<number>(`${BASE}/read`, { ids })
  return data
}

export async function markAllAppNotificationsRead(): Promise<number> {
  const { data } = await apiClient.post<number>(`${BASE}/read-all`)
  return data
}

export async function deleteAppNotification(id: string): Promise<number> {
  const { data } = await apiClient.delete<number>(`${BASE}/${id}`)
  return data
}
