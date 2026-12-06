import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useInfiniteQuery, type QueryKey } from '@tanstack/react-query'
import { Alert, Button, Drawer, Empty, Segmented, Spin, Tag, Typography, theme } from 'antd'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import type { ApiKeyRequest, ApiKeyRequestStatus } from './models'

const PAGE = 50

export interface ApiKeyUsageDrawerProps {
  apiKey: { id: string; name: string } | null
  onClose: () => void
  /** The cache key of one filtered log; each screen keeps it under its own module's keys. */
  queryKey: (id: string, status: ApiKeyRequestStatus | undefined) => QueryKey
  /** A page of the log, newest first; `before` is the last row's time of the previous page. */
  load: (id: string, params: { status?: ApiKeyRequestStatus; before?: string; limit?: number }) => Promise<ApiKeyRequest[]>
}

/** A key's usage log, newest first, a page at a time. Used by the owner's screen and the admin's. */
export function ApiKeyUsageDrawer({ apiKey, onClose, queryKey, load }: ApiKeyUsageDrawerProps) {
  const { t, i18n } = useTranslation()
  const { token } = theme.useToken()
  const { timeZone } = usePreferences()
  const [status, setStatus] = useState<ApiKeyRequestStatus | 'all'>('all')
  const filter = status === 'all' ? undefined : status
  const requests = useInfiniteQuery({
    queryKey: queryKey(apiKey?.id ?? '', filter),
    queryFn: ({ pageParam }) => load(apiKey!.id, { status: filter, before: pageParam, limit: PAGE }),
    initialPageParam: undefined as string | undefined,
    getNextPageParam: (page) => (page.length < PAGE ? undefined : page[page.length - 1].occurredAt),
    enabled: apiKey !== null,
  })
  const rows = requests.data?.pages.flat() ?? []
  const when = new Intl.DateTimeFormat(i18n.language, { dateStyle: 'short', timeStyle: 'medium', timeZone })

  function statusTag(r: ApiKeyRequest) {
    if (r.status < 400) return null
    return <Tag color={r.status >= 500 ? 'red' : 'gold'}>{r.status}</Tag>
  }

  return (
    <Drawer
      open={apiKey !== null}
      onClose={onClose}
      title={t('apiKeys.usage.title', { name: apiKey?.name })}
      size={640}
      destroyOnHidden
      afterOpenChange={(open) => !open && setStatus('all')}
    >
      <div className="flex flex-col gap-4">
        <Segmented
          value={status}
          onChange={(v) => setStatus(v as typeof status)}
          options={[
            { value: 'all', label: t('apiKeys.usage.all') },
            { value: 'errors', label: t('apiKeys.usage.errors') },
            { value: 'denied', label: t('apiKeys.usage.denied') },
          ]}
        />

        {requests.error ? (
          <Alert type="error" showIcon title={requests.error.message} />
        ) : requests.isLoading ? (
          <Spin />
        ) : rows.length === 0 ? (
          <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={status === 'all' ? t('apiKeys.usage.empty') : t('apiKeys.usage.emptyFiltered')} />
        ) : (
          <div className="overflow-hidden rounded-xl" style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}>
            {rows.map((r, i) => (
              <div
                key={`${r.occurredAt}-${i}`}
                className="flex flex-col gap-0.5 border-x-0 border-b border-t-0 border-solid px-4 py-2 last:border-b-0"
                style={{ borderColor: token.colorBorderSecondary }}
              >
                <div className="flex min-w-0 items-center gap-2">
                  <Typography.Text strong className="shrink-0 text-xs">{r.method}</Typography.Text>
                  <Typography.Text className="min-w-0 truncate text-sm" title={r.operation}>{shortOperation(r.operation)}</Typography.Text>
                  {statusTag(r)}
                </div>
                <Typography.Text type="secondary" className="text-xs tabular-nums">
                  {[when.format(new Date(r.occurredAt)), `${r.durationMs} ms`, r.ip].filter(Boolean).join(' · ')}
                </Typography.Text>
              </div>
            ))}
          </div>
        )}

        {requests.hasNextPage && (
          <Button className="self-center" loading={requests.isFetchingNextPage} onClick={() => void requests.fetchNextPage()}>
            {t('apiKeys.usage.more')}
          </Button>
        )}
      </div>
    </Drawer>
  )
}

/** The route template without the version prefix every route shares. */
function shortOperation(operation: string): string {
  return operation.replace(/^\/api\/v\{version(:apiVersion)?\}/, '')
}
