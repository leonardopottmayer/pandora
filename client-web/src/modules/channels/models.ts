/** `app` is the bell inside Pandora: always usable, it needs no address. */
export type ChannelId = 'email' | 'telegram' | 'app'

/** All channels the settings screen can present, in display order. */
export const ALL_CHANNELS: ChannelId[] = ['app', 'email', 'telegram']

const CHANNEL_LABELS: Record<ChannelId, string> = { app: 'App', email: 'E-mail', telegram: 'Telegram' }

export function channelLabel(channel: ChannelId): string {
  return CHANNEL_LABELS[channel]
}

/** Categories the user can configure. Security categories are mandatory and not shown. */
export const NOTIFICATION_CATEGORIES = ['agenda.reminder', 'agenda.task', 'agenda.event', 'goals.reminder', 'study.reminder', 'communications.mailbox', 'career.import', 'radar.now', 'radar.digest', 'radar.briefing'] as const
export type NotificationCategory = (typeof NOTIFICATION_CATEGORIES)[number]

export interface UserChannel {
  channel: ChannelId
  address: string
  isVerified: boolean
  isEnabled: boolean
  disabledReason: string | null
  verifiedAt: string | null
}

export interface ChannelLink {
  /** Deep link the user taps to finish linking. */
  url: string
  expiresAt: string
}

export interface NotificationPreference {
  category: string
  channels: ChannelId[]
}

/** What happens to a notification that lands inside the quiet-hours window. */
export type QuietHoursBehaviour = 'suppress' | 'deliver-anyway'

export const QUIET_HOURS_BEHAVIOURS: QuietHoursBehaviour[] = ['suppress', 'deliver-anyway']

/**
 * Cross-category delivery settings. When quiet hours are off, the time/behaviour fields are null.
 * Times are "HH:mm" wall-clock in the user's own time zone.
 */
export interface NotificationSettings {
  quietHoursEnabled: boolean
  quietHoursStart: string | null
  quietHoursEnd: string | null
  quietHoursBehaviour: QuietHoursBehaviour | null
}

export type NotificationStatus = 'Pending' | 'Sending' | 'Sent' | 'Failed' | 'Dead'

/** All statuses, in lifecycle order — drives the history filter. */
export const NOTIFICATION_STATUSES: NotificationStatus[] = [
  'Pending',
  'Sending',
  'Sent',
  'Failed',
  'Dead',
]

/** One row of the delivery history: what went out, on which channel, and how it ended. */
export interface NotificationHistoryItem {
  id: string
  channel: ChannelId
  category: string | null
  templateKey: string
  subject: string
  status: NotificationStatus
  attemptCount: number
  lastError: string | null
  provider: string | null
  correlationId: string
  groupId: string | null
  createdAt: string
  updatedAt: string | null
}

export interface DeliveryHistoryFilters {
  status?: NotificationStatus
  channel?: ChannelId
  category?: string
}

/** A process's state; null on a plain notification. */
export type AppNotificationState = 'running' | 'done' | 'failed'

/** One notification in the bell. A process (an import) is one of these, updated in place. */
export interface AppNotification {
  id: string
  category: string
  processKey: string | null
  state: AppNotificationState | null
  step: number | null
  steps: number | null
  title: string
  body: string
  /** A path inside the app. */
  link: string | null
  read: boolean
  createdAt: string
  updatedAt: string | null
}

export interface AppNotificationPage {
  items: AppNotification[]
  unread: number
}
