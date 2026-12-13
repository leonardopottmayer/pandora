import { useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Button, Dropdown, Input, Select, Table, Typography, theme } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { EllipsisOutlined, SearchOutlined } from '@ant-design/icons'
import { ApiKeyUsageDrawer } from '@/components/apiKeys/ApiKeyUsageDrawer'
import { expiryTag } from '@/components/apiKeys/expiryTag'
import { PageHeading } from '@/components/settings/PageHeading'
import { toErrorMessage } from '@/lib/api/envelope'
import { timeAgo } from '@/lib/timeAgo'
import { usePermission } from '@/modules/identity/hooks/useAccess'
import type { ApiKeyKind } from '@/modules/identity/models'
import type { AdminApiKeyDto } from '../../models'
import { adminKeys } from '../../hooks/queryKeys'
import { useAdminApiKeys, useRevokeAdminApiKey } from '../../hooks/useAdmin'
import * as adminService from '../../services/admin.service'
import { AdminError } from '../../components/AdminError'

const KINDS: ApiKeyKind[] = ['agent', 'integration', 'desktop', 'app']

/** Every active API key of every account: what it reaches, when it was used, and a way to revoke it. */
export function AdminApiKeysPage() {
  const { t, i18n } = useTranslation()
  const { message, modal } = App.useApp()
  const { token } = theme.useToken()
  const canManage = usePermission('admin.keys.manage')
  const { data, isLoading, error } = useAdminApiKeys()
  const revoke = useRevokeAdminApiKey()

  const [search, setSearch] = useState('')
  const [kind, setKind] = useState<ApiKeyKind | undefined>()
  const [usageOf, setUsageOf] = useState<AdminApiKeyDto | null>(null)
  const [scrollEl, setScrollEl] = useState<HTMLDivElement | null>(null)

  const keys = useMemo(() => {
    const term = search.trim().toLowerCase()
    return (data ?? []).filter(
      (k) =>
        (!kind || k.kind === kind) &&
        (!term || [k.name, k.ownerName, k.ownerEmail].some((v) => v?.toLowerCase().includes(term))),
    )
  }, [data, search, kind])

  if (error) return <AdminError error={error} />

  function confirmRevoke(key: AdminApiKeyDto) {
    modal.confirm({
      title: t('apiKeys.revokeTitle', { name: key.name }),
      content: t('admin.apiKeys.revokeDesc', { owner: key.ownerName ?? t('admin.audit.gone') }),
      okText: t('apiKeys.revoke'),
      okButtonProps: { danger: true },
      onOk: async () => {
        try {
          await revoke.mutateAsync(key.id)
          message.success(t('apiKeys.revoked'))
        } catch (err) {
          message.error(toErrorMessage(err, t('apiKeys.revokeError')))
        }
      },
    })
  }

  const columns: ColumnsType<AdminApiKeyDto> = [
    {
      title: t('admin.apiKeys.key'),
      key: 'key',
      render: (_, key) => (
        <div className="flex min-w-0 flex-col">
          <span className="flex flex-wrap items-center gap-2">
            <span className="truncate">{key.name}</span>
            {expiryTag(key.expiresAt, t)}
          </span>
          <Typography.Text type="secondary" className="truncate text-xs">
            {[key.ownerName ?? t('admin.audit.gone'), key.keyHint, t(`apiKeys.kind.${key.kind}`)].join(' · ')}
          </Typography.Text>
        </div>
      ),
    },
    {
      title: t('admin.apiKeys.access'),
      key: 'access',
      width: 160,
      responsive: ['md'],
      render: (_, key) =>
        key.access === 'full' ? t('apiKeys.access.full') : t('apiKeys.permissionCount', { count: key.permissions.length }),
    },
    {
      title: t('admin.apiKeys.lastUsed'),
      dataIndex: 'lastUsedAt',
      width: 160,
      responsive: ['lg'],
      render: (value: string | null) => (value ? timeAgo(value, i18n.language) : t('apiKeys.neverUsed')),
    },
    {
      key: 'actions',
      width: 56,
      align: 'right',
      render: (_, key) => (
        <span onClick={(e) => e.stopPropagation()}>
          <Dropdown
            trigger={['click']}
            placement="bottomRight"
            menu={{
              items: [
                { key: 'usage', label: t('apiKeys.usage.open'), onClick: () => setUsageOf(key) },
                ...(canManage
                  ? [
                      { type: 'divider' as const },
                      { key: 'revoke', danger: true, label: t('apiKeys.revoke'), onClick: () => confirmRevoke(key) },
                    ]
                  : []),
              ],
            }}
          >
            <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('apiKeys.moreActions', { name: key.name })} />
          </Dropdown>
        </span>
      ),
    },
  ]

  return (
    <div className="flex flex-col gap-6 lg:h-[calc(100dvh-112px)]">
      <div className="flex shrink-0 flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.adminApiKeys')} description={t('admin.apiKeys.subtitle')} />
      </div>

      <div className="flex shrink-0 flex-wrap items-center gap-3">
        <Input
          allowClear
          prefix={<SearchOutlined />}
          placeholder={t('admin.apiKeys.search')}
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          className="w-full sm:w-64"
        />
        <Select
          allowClear
          placeholder={t('admin.apiKeys.anyKind')}
          value={kind}
          onChange={setKind}
          options={KINDS.map((k) => ({ value: k, label: t(`apiKeys.kind.${k}`) }))}
          className="w-full sm:w-48"
          aria-label={t('admin.apiKeys.filterByKind')}
        />
      </div>

      <div
        className="flex flex-col overflow-hidden rounded-xl lg:min-h-0 lg:flex-1"
        style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}
      >
        <div ref={setScrollEl} className="overflow-x-auto lg:min-h-0 lg:flex-1 lg:overflow-auto">
          <Table
            rowKey="id"
            tableLayout="fixed"
            sticky={scrollEl ? { getContainer: () => scrollEl } : undefined}
            loading={isLoading}
            dataSource={keys}
            columns={columns}
            pagination={false}
            onRow={(key) => ({ onClick: () => setUsageOf(key), className: 'cursor-pointer' })}
            locale={{ emptyText: t('admin.apiKeys.empty') }}
          />
        </div>
        <div
          className="shrink-0 border-x-0 border-b-0 border-t border-solid px-4 py-2 text-xs"
          style={{ borderColor: token.colorBorderSecondary, color: token.colorTextSecondary }}
        >
          {t('admin.apiKeys.count', { count: keys.length })}
        </div>
      </div>

      <ApiKeyUsageDrawer
        apiKey={usageOf}
        onClose={() => setUsageOf(null)}
        queryKey={adminKeys.apiKeyRequests}
        load={adminService.listApiKeyRequests}
      />
    </div>
  )
}
