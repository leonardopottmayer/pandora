import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Button, Dropdown, Form, Input, Modal, Skeleton, Typography } from 'antd'
import { EllipsisOutlined, PlusOutlined } from '@ant-design/icons'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { SettingRow } from '@/components/settings/SettingRow'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { toErrorMessage } from '@/lib/api/envelope'
import { timeAgo } from '@/lib/timeAgo'
import { usePreferences } from '../context/preferences-context'
import * as passkeysService from '../services/passkeys.service'
import type { Passkey } from '../models'

const PASSKEYS_KEY = ['identity', 'passkeys']

type Editing = { mode: 'add' } | { mode: 'rename' | 'remove'; passkey: Passkey }

/** The user's passkeys: add (password, then the device's sheet), rename, remove (password). */
export function PasskeysSection() {
  const { t, i18n } = useTranslation()
  const { message } = App.useApp()
  const { timeZone } = usePreferences()
  const queryClient = useQueryClient()
  const [editing, setEditing] = useState<Editing | null>(null)
  const [form] = Form.useForm()

  const passkeys = useQuery({ queryKey: PASSKEYS_KEY, queryFn: passkeysService.listPasskeys })

  const save = useMutation({
    mutationFn: async (values: { name?: string; password?: string }) => {
      if (editing!.mode === 'add') return passkeysService.addPasskey(values.password!, values.name!.trim())
      if (editing!.mode === 'rename') return passkeysService.renamePasskey(editing!.passkey.id, values.name!.trim())
      await passkeysService.removePasskey(editing!.passkey.id, values.password!)
      return true
    },
    onSuccess: (done) => {
      // Null: the user closed the device's sheet; keep the modal open to try again.
      if (done === null) return
      message.success(t(`passkeys.done.${editing!.mode}`))
      setEditing(null)
      void queryClient.invalidateQueries({ queryKey: PASSKEYS_KEY })
    },
    onError: (err) => message.error(toErrorMessage(err, t('passkeys.saveError'))),
  })

  function open(next: Editing) {
    form.resetFields()
    if (next.mode === 'rename') form.setFieldValue('name', next.passkey.name)
    setEditing(next)
  }

  const date = new Intl.DateTimeFormat(i18n.language, { dateStyle: 'short', timeZone })
  const describe = (p: Passkey) =>
    [
      t('passkeys.created', { date: date.format(new Date(p.createdAt)) }),
      p.lastUsedAt ? t('passkeys.lastUsed', { when: timeAgo(p.lastUsedAt, i18n.language) }) : t('passkeys.neverUsed'),
      p.backedUp ? t('passkeys.synced') : null,
    ]
      .filter(Boolean)
      .join(' · ')

  return (
    <SettingsSection
      title={t('passkeys.title')}
      extra={
        passkeysService.passkeysSupported() && (
          <Button size="small" icon={<PlusOutlined />} onClick={() => open({ mode: 'add' })}>
            {t('passkeys.add')}
          </Button>
        )
      }
    >
      {passkeys.isLoading ? (
        <Skeleton active className="p-4" />
      ) : passkeys.data?.length ? (
        passkeys.data.map((p) => (
          <SettingRow
            key={p.id}
            label={p.name}
            description={describe(p)}
            control={
              <Dropdown
                trigger={['click']}
                placement="bottomRight"
                menu={{
                  items: [
                    { key: 'rename', label: t('passkeys.rename'), onClick: () => open({ mode: 'rename', passkey: p }) },
                    { type: 'divider' },
                    { key: 'remove', danger: true, label: t('passkeys.remove'), onClick: () => open({ mode: 'remove', passkey: p }) },
                  ],
                }}
              >
                <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('passkeys.moreActions', { name: p.name })} />
              </Dropdown>
            }
          />
        ))
      ) : (
        <Typography.Paragraph type="secondary" className="!mb-0 p-4">
          {t('passkeys.empty')}
        </Typography.Paragraph>
      )}

      <Modal
        open={editing != null}
        title={editing && (editing.mode === 'add' ? t('passkeys.addTitle') : t(`passkeys.${editing.mode}Title`, { name: editing.passkey.name }))}
        onCancel={() => setEditing(null)}
        okText={editing && t(`passkeys.${editing.mode}`)}
        okButtonProps={{ loading: save.isPending, danger: editing?.mode === 'remove' }}
        onOk={() => form.submit()}
        forceRender
      >
        <Form form={form} layout="vertical" className="mt-4" onFinish={save.mutate}>
          {editing?.mode === 'add' && (
            <Typography.Paragraph type="secondary">{t('passkeys.addDesc')}</Typography.Paragraph>
          )}
          {editing?.mode === 'remove' && (
            <Typography.Paragraph type="secondary">{t('passkeys.removeDesc')}</Typography.Paragraph>
          )}
          {editing?.mode !== 'remove' && (
            <Form.Item
              name="name"
              label={t('passkeys.name')}
              extra={editing?.mode === 'add' ? t('passkeys.nameHint') : undefined}
              rules={[{ required: true, whitespace: true, max: 100, message: t('passkeys.nameRequired') }]}
            >
              <Input maxLength={100} />
            </Form.Item>
          )}
          {editing?.mode !== 'rename' && (
            <Form.Item
              name="password"
              label={t('security.passwordLabel')}
              rules={[{ required: true, message: t('security.passwordRequired') }]}
            >
              <Input.Password autoComplete="current-password" />
            </Form.Item>
          )}
        </Form>
      </Modal>
    </SettingsSection>
  )
}
