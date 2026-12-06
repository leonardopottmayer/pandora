import type { TFunction } from 'i18next'
import { Tag } from 'antd'

const DAY = 24 * 3600 * 1000

/** Shown only when it matters: the key expired, or expires within a week. */
export function expiryTag(expiresAt: string | null, t: TFunction) {
  if (!expiresAt) return null
  const left = new Date(expiresAt).getTime() - Date.now()
  if (left <= 0) return <Tag color="red">{t('apiKeys.expired')}</Tag>
  if (left <= 7 * DAY) return <Tag color="gold">{t('apiKeys.expiresIn', { count: Math.ceil(left / DAY) })}</Tag>
  return null
}
