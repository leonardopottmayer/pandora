import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { TFunction } from 'i18next'
import { Alert, App, Button, Dropdown, Empty, Skeleton, Space, Tag } from 'antd'
import { EllipsisOutlined, PlusOutlined, ReadOutlined } from '@ant-design/icons'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { ApiKeyUsageDrawer } from '@/components/apiKeys/ApiKeyUsageDrawer'
import { expiryTag } from '@/components/apiKeys/expiryTag'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingRow } from '@/components/settings/SettingRow'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { toErrorMessage } from '@/lib/api/envelope'
import { timeAgo } from '@/lib/timeAgo'
import { desktopSettingsKey, useDesktop, type DesktopSettings, type PandoraDesktop } from '@/lib/desktop'
import { usePreferences } from '../../context/preferences-context'
import { identityKeys, useApiKeys, useRevokeApiKey, useRotateApiKey } from '../../hooks/useApiKeys'
import * as apiKeysService from '../../services/apiKeys.service'
import * as devicesService from '../../services/devices.service'
import type { ApiKey, ApiKeySecret, Device } from '../../models'
import { ApiKeyFormModal } from './ApiKeyFormModal'
import { ApiKeySecretModal } from './ApiKeySecretModal'

/**
 * Every key of the user, the paired computers' included. Inside Pandora Desktop the page also pairs
 * (or disconnects) the computer it runs on, which creates (or revokes) a `desktop` key.
 */
export function ApiKeysPage() {
  const { t, i18n } = useTranslation()
  const { message, modal } = App.useApp()
  const { timeZone } = usePreferences()
  const desktop = useDesktop()

  const keys = useApiKeys()
  const revoke = useRevokeApiKey()
  const rotate = useRotateApiKey()
  const devices = useQuery({ queryKey: identityKeys.devices(), queryFn: devicesService.listDevices, enabled: desktop !== null })
  const desktopSettings = useQuery({
    queryKey: desktopSettingsKey,
    queryFn: () => desktop!.invoke<DesktopSettings>('desktop.getSettings'),
    enabled: desktop !== null,
  })

  const [editing, setEditing] = useState<ApiKey | null | undefined>(undefined) // null = new
  const [secret, setSecret] = useState<ApiKeySecret | null>(null)
  const [usageOf, setUsageOf] = useState<ApiKey | null>(null)

  const loadError = keys.error ?? devices.error ?? desktopSettings.error

  function confirmRevoke(key: ApiKey) {
    modal.confirm({
      title: t('apiKeys.revokeTitle', { name: key.name }),
      content: key.kind === 'desktop' ? t('apiKeys.revokeDesktop') : t('apiKeys.revokeDesc'),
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

  function confirmRotate(key: ApiKey) {
    modal.confirm({
      title: t('apiKeys.rotateTitle', { name: key.name }),
      content: t('apiKeys.rotateDesc'),
      okText: t('apiKeys.rotate'),
      onOk: async () => {
        try {
          setSecret(await rotate.mutateAsync(key.id))
        } catch (err) {
          message.error(toErrorMessage(err, t('apiKeys.rotateError')))
        }
      },
    })
  }

  function renderKey(key: ApiKey) {
    const desktopKey = key.kind === 'desktop'
    const open = () => (desktopKey ? setUsageOf(key) : setEditing(key))
    return (
      <div key={key.id} className="cursor-pointer" onClick={open}>
        <SettingRow
          label={
            <Space size={8} wrap>
              <span>{key.name}</span>
              <Tag>{t(`apiKeys.kind.${key.kind}`)}</Tag>
              {expiryTag(key.expiresAt, t)}
            </Space>
          }
          description={describe(key, t, i18n.language, timeZone)}
          control={
            <span onClick={(e) => e.stopPropagation()}>
              <Dropdown
                trigger={['click']}
                placement="bottomRight"
                menu={{
                  items: [
                    { key: 'usage', label: t('apiKeys.usage.open'), onClick: () => setUsageOf(key) },
                    ...(desktopKey
                      ? []
                      : [
                          { key: 'edit', label: t('apiKeys.edit'), onClick: () => setEditing(key) },
                          { key: 'rotate', label: t('apiKeys.rotate'), onClick: () => confirmRotate(key) },
                        ]),
                    { type: 'divider' as const },
                    { key: 'revoke', danger: true, label: t('apiKeys.revoke'), onClick: () => confirmRevoke(key) },
                  ],
                }}
              >
                <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('apiKeys.moreActions', { name: key.name })} />
              </Dropdown>
            </span>
          }
        />
      </div>
    )
  }

  return (
    <div className="mx-auto flex max-w-3xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('apiKeys.title')} description={t('apiKeys.subtitle')} />
        <Space wrap>
          <Button icon={<ReadOutlined />} href="/api/docs" target="_blank" rel="noreferrer">
            {t('apiKeys.docs')}
          </Button>
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setEditing(null)}>
            {t('apiKeys.new')}
          </Button>
        </Space>
      </div>

      {desktop && desktopSettings.data && devices.data && (
        <ThisComputer
          desktop={desktop}
          settings={desktopSettings.data}
          paired={devices.data.find((d) => d.id === desktopSettings.data.deviceId) ?? null}
        />
      )}

      {loadError ? (
        <Alert type="error" showIcon title={loadError.message} />
      ) : keys.isLoading ? (
        <Skeleton active />
      ) : keys.data?.length === 0 ? (
        <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={t('apiKeys.empty')} />
      ) : (
        <SettingsSection>{keys.data?.map(renderKey)}</SettingsSection>
      )}

      <ApiKeyFormModal
        open={editing !== undefined}
        apiKey={editing}
        onClose={() => setEditing(undefined)}
        onCreated={(created) => {
          setEditing(undefined)
          setSecret(created)
        }}
      />
      <ApiKeySecretModal secret={secret} onClose={() => setSecret(null)} />
      <ApiKeyUsageDrawer
        apiKey={usageOf}
        onClose={() => setUsageOf(null)}
        queryKey={identityKeys.apiKeyRequests}
        load={apiKeysService.listApiKeyRequests}
      />
    </div>
  )
}

function describe(key: ApiKey, t: TFunction, language: string, timeZone: string): string {
  const date = new Intl.DateTimeFormat(language, { dateStyle: 'short', timeZone })
  return [
    key.keyHint,
    key.access === 'full' ? t('apiKeys.access.full') : t('apiKeys.permissionCount', { count: key.permissions.length }),
    key.lastUsedAt ? t('apiKeys.lastUsed', { when: timeAgo(key.lastUsedAt, language) }) : t('apiKeys.neverUsed'),
    key.expiresAt ? t('apiKeys.expiresOn', { date: date.format(new Date(key.expiresAt)) }) : null,
  ]
    .filter(Boolean)
    .join(' · ')
}

/** Pairs the computer Pandora Desktop runs on, or disconnects it. */
function ThisComputer({ desktop, settings, paired }: { desktop: PandoraDesktop; settings: DesktopSettings; paired: Device | null }) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const queryClient = useQueryClient()

  function refresh() {
    void queryClient.invalidateQueries({ queryKey: identityKeys.all })
    void queryClient.invalidateQueries({ queryKey: desktopSettingsKey })
  }

  const connect = useMutation({
    mutationFn: async () => {
      const { device, key } = await devicesService.registerDevice({ name: settings.machineName, platform: settings.platform, form: settings.form })
      await desktop.invoke('desktop.storeCredential', { deviceId: device.id, key })
    },
    onSuccess: () => {
      refresh()
      message.success(t('devices.connected'))
    },
    onError: (e) => message.error(toErrorMessage(e, t('devices.connectError'))),
  })

  const disconnect = useMutation({
    mutationFn: async (id: string) => {
      await devicesService.revokeDevice(id)
      // The computer also drops the key it keeps.
      await desktop.invoke('desktop.forgetCredential')
    },
    onSuccess: refresh,
    onError: (e) => message.error(toErrorMessage(e, t('apiKeys.revokeError'))),
  })

  return (
    <SettingsSection title={t('devices.groupThisComputer')}>
      <SettingRow
        label={paired ? t('devices.pairedAs', { name: paired.name }) : t('devices.notPaired')}
        description={paired ? t('devices.pairedDesc') : t('devices.notPairedDesc')}
        control={
          paired ? (
            <Button loading={disconnect.isPending} onClick={() => disconnect.mutate(paired.id)}>
              {t('devices.disconnect')}
            </Button>
          ) : (
            <Button loading={connect.isPending} onClick={() => connect.mutate()}>
              {t('devices.connect')}
            </Button>
          )
        }
      />
    </SettingsSection>
  )
}
