import { useEffect, useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Alert, App, DatePicker, Form, Input, Modal, Radio, Tag } from 'antd'
import dayjs, { type Dayjs } from 'dayjs'
import { toErrorMessage } from '@/lib/api/envelope'
import { PermissionMatrix } from '@/components/permissions/PermissionMatrix'
import { catalogFromKeys } from '@/components/permissions/catalog'
import { permissionLabel } from '@/components/permissions/labels'
import { useAuth } from '../../context/auth-context'
import { useCreateApiKey, useUpdateApiKey } from '../../hooks/useApiKeys'
import type { ApiKey, ApiKeySecret } from '../../models'

type AccessChoice = 'full' | 'read' | 'choose'

interface FormValues {
  name: string
  kind: 'agent' | 'integration'
  expiresAt?: Dayjs | null
  access: AccessChoice
}

interface ApiKeyFormModalProps {
  open: boolean
  /** Key being edited; absent = create. */
  apiKey?: ApiKey | null
  onClose: () => void
  /** After creating: the secret, to show once. */
  onCreated: (created: ApiKeySecret) => void
}

const sameSet = (a: readonly string[], b: readonly string[]) => a.length === b.length && a.every((k) => b.includes(k))

export function ApiKeyFormModal({ open, apiKey, onClose, onCreated }: ApiKeyFormModalProps) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const { user } = useAuth()
  const [form] = Form.useForm<FormValues>()
  const create = useCreateApiKey()
  const update = useUpdateApiKey()
  const isEdit = !!apiKey

  // The key may only get what its owner holds now.
  const held = useMemo(() => user?.permissions ?? [], [user])
  const catalog = useMemo(() => catalogFromKeys(held), [held])
  const heldReads = useMemo(() => held.filter((k) => k.endsWith('.read')), [held])
  const [chosen, setChosen] = useState<Set<string>>(new Set())
  // Reset on open, during render rather than in the effect (react-hooks/set-state-in-effect).
  const [prevOpen, setPrevOpen] = useState(false)
  if (open !== prevOpen) {
    setPrevOpen(open)
    if (open) setChosen(new Set(apiKey ? apiKey.permissions.filter((k) => held.includes(k)) : []))
  }
  const access = Form.useWatch('access', form)

  // Listed on the key but no longer held: kept by the backend, unusable, dropped on save.
  const lost = apiKey?.access === 'listed' ? apiKey.permissions.filter((k) => !held.includes(k)) : []

  useEffect(() => {
    if (!open) return
    form.resetFields()
    if (apiKey) {
      const kept = apiKey.permissions.filter((k) => held.includes(k))
      form.setFieldsValue({
        name: apiKey.name,
        expiresAt: apiKey.expiresAt ? dayjs(apiKey.expiresAt) : null,
        access: apiKey.access === 'full' ? 'full' : sameSet(kept, heldReads) ? 'read' : 'choose',
      })
    } else {
      form.setFieldsValue({ kind: 'agent', access: 'read' })
    }
  }, [open, apiKey, form, held, heldReads])

  async function submit(values: FormValues) {
    const permissions = values.access === 'full' ? [] : values.access === 'read' ? heldReads : [...chosen]
    if (values.access !== 'full' && permissions.length === 0) {
      message.error(t('apiKeys.form.noPermissions'))
      return
    }
    const input = {
      name: values.name.trim(),
      access: values.access === 'full' ? ('full' as const) : ('listed' as const),
      permissions,
      expiresAt: values.expiresAt ? values.expiresAt.endOf('day').toISOString() : null,
    }
    try {
      if (apiKey) {
        await update.mutateAsync({ id: apiKey.id, input })
        message.success(t('apiKeys.saved'))
        onClose()
      } else {
        onCreated(await create.mutateAsync({ ...input, kind: values.kind }))
      }
    } catch (err) {
      message.error(toErrorMessage(err, t('apiKeys.saveError')))
    }
  }

  return (
    <Modal
      open={open}
      title={isEdit ? t('apiKeys.form.editTitle') : t('apiKeys.form.newTitle')}
      width={720}
      okText={isEdit ? t('common.save') : t('apiKeys.form.create')}
      confirmLoading={create.isPending || update.isPending}
      onOk={() => form.submit()}
      onCancel={onClose}
      destroyOnHidden
      styles={{ body: { maxHeight: 'calc(100dvh - 260px)', overflowY: 'auto', paddingRight: 8 } }}
    >
      <Form form={form} layout="vertical" onFinish={submit} requiredMark={false}>
        <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
          <Form.Item name="name" label={t('apiKeys.form.name')} rules={[{ required: true, whitespace: true, message: t('apiKeys.form.nameRequired') }]}>
            <Input maxLength={100} placeholder={t('apiKeys.form.namePlaceholder')} />
          </Form.Item>
          <Form.Item name="expiresAt" label={t('apiKeys.form.expiresAt')} extra={t('apiKeys.form.expiresAtHint')}>
            <DatePicker className="w-full" format="DD/MM/YYYY" disabledDate={(d) => d.isBefore(dayjs(), 'day')} />
          </Form.Item>
        </div>

        {!isEdit && (
          <Form.Item name="kind" label={t('apiKeys.form.kind')} extra={t('apiKeys.form.kindHint')}>
            <Radio.Group
              options={[
                { value: 'agent', label: t('apiKeys.kind.agent') },
                { value: 'integration', label: t('apiKeys.kind.integration') },
              ]}
            />
          </Form.Item>
        )}

        <Form.Item name="access" label={t('apiKeys.form.access')} extra={t(`apiKeys.form.accessHint.${access ?? 'read'}`)}>
          <Radio.Group
            options={[
              { value: 'full', label: t('apiKeys.access.full') },
              { value: 'read', label: t('apiKeys.access.read') },
              { value: 'choose', label: t('apiKeys.access.choose') },
            ]}
          />
        </Form.Item>

        {lost.length > 0 && (
          <Alert
            className="mb-4"
            type="warning"
            showIcon
            title={t('apiKeys.form.lost')}
            description={
              <div className="flex flex-wrap gap-1">
                {lost.map((k) => (
                  <Tag key={k} className="line-through">{permissionLabel(t, k)}</Tag>
                ))}
              </div>
            }
          />
        )}

        {access === 'choose' && (
          <PermissionMatrix catalog={catalog} value={chosen} onChange={setChosen} isFeatureOn={() => true} />
        )}
      </Form>
    </Modal>
  )
}
