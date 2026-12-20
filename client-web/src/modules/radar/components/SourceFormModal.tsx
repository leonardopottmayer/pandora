import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Alert, App, Button, Form, Input, InputNumber, Modal, Segmented, Select, Switch, Typography, theme } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import { useFollowSource, usePlugins, useResolveSource, useUpdateSource } from '../hooks/useRadar'
import { NEWS_PRESETS, NO_FILTERS } from '../lib/radar'
import { DELIVERIES, type Delivery, type ResolvedSourceDto, type SourceDto } from '../models'

const AUTO = 'auto'
const INTERVALS = [15, 30, 60, 180, 360, 720, 1440]

interface SourceFormValues {
  plugin: string
  values: Record<string, string>
  name?: string
  delivery: Delivery
  intervalMinutes: number
  noShorts: boolean
  noLives: boolean
  paused: boolean
}

/**
 * Follow (no `source`): pick a plugin or paste and let the server guess, find what it resolves to, then choose
 * delivery and filters. Edit (`source`): only the name, delivery, interval, filters and pause change.
 */
export function SourceFormModal({ open, radarId, source, onClose }: { open: boolean; radarId: string; source: SourceDto | null; onClose: () => void }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { message } = App.useApp()
  const [form] = Form.useForm<SourceFormValues>()
  const { data: plugins = [] } = usePlugins()
  const resolve = useResolveSource()
  const follow = useFollowSource()
  const update = useUpdateSource()
  const [resolved, setResolved] = useState<ResolvedSourceDto | null>(null)
  const pluginKey = Form.useWatch('plugin', form) ?? AUTO
  const plugin = plugins.find((p) => p.key === pluginKey)
  const isYouTube = (source?.plugin ?? resolved?.plugin ?? pluginKey) === 'youtube'

  useEffect(() => {
    if (!open) return
    resolve.reset()
    form.resetFields()
    if (source)
      form.setFieldsValue({
        name: source.name,
        delivery: source.delivery,
        intervalMinutes: source.intervalMinutes,
        noShorts: source.filters.noShorts,
        noLives: source.filters.noLives,
        paused: source.status === 'paused',
      })
    // eslint-disable-next-line react-hooks/exhaustive-deps -- reset once per opening
  }, [open, source])

  function close() {
    setResolved(null)
    onClose()
  }

  async function find() {
    const values = clean(form.getFieldValue('values'))
    if (!Object.keys(values).length) return
    try {
      setResolved(await resolve.mutateAsync({ plugin: pluginKey === AUTO ? null : pluginKey, values }))
    } catch {
      setResolved(null)
    }
  }

  async function submit(v: SourceFormValues) {
    try {
      if (source) {
        await update.mutateAsync({
          id: source.id,
          body: {
            radarId: source.radarId,
            name: v.name?.trim() || source.name,
            filters: { ...source.filters, noShorts: v.noShorts, noLives: v.noLives },
            delivery: v.delivery,
            intervalMinutes: v.intervalMinutes,
            paused: v.paused,
          },
        })
        message.success(t('radar.sourceSaved'))
      } else {
        if (!resolved) return
        await follow.mutateAsync({
          radarId,
          plugin: resolved.plugin,
          values: clean(v.values),
          filters: { ...NO_FILTERS, noShorts: v.noShorts, noLives: v.noLives },
          delivery: v.delivery,
          intervalMinutes: v.intervalMinutes,
        })
        message.success(t('radar.followed', { name: resolved.name }))
      }
      close()
    } catch (err) {
      message.error(toErrorMessage(err, t('radar.saveError')))
    }
  }

  const fields = pluginKey === AUTO || !plugin ? [{ key: 'input', labelKey: 'radar.fields.address', type: 'text', required: true, default: null }] : plugin.fields

  return (
    <Modal
      open={open}
      title={t(source ? 'radar.editSourceTitle' : 'radar.followTitle')}
      width={640}
      onCancel={close}
      onOk={() => form.submit()}
      okText={t(source ? 'common.save' : 'radar.follow')}
      cancelText={t('common.cancel')}
      okButtonProps={{ loading: follow.isPending || update.isPending, disabled: !source && !resolved }}
    >
      <Form
        form={form}
        layout="vertical"
        requiredMark={false}
        onFinish={submit}
        initialValues={{ plugin: AUTO, values: {}, delivery: 'digest', intervalMinutes: 60, noShorts: false, noLives: false, paused: false }}
        onValuesChange={(changed) => {
          if ('plugin' in changed || 'values' in changed) setResolved(null)
        }}
      >
        {source ? (
          <Form.Item name="name" label={t('radar.form.name')} rules={[{ required: true, whitespace: true, max: 200 }]}>
            <Input maxLength={200} />
          </Form.Item>
        ) : (
          <>
            <Form.Item label={t('radar.form.newsPreset')} extra={t('radar.form.newsPresetHint')}>
              <Select
                allowClear
                showSearch={{ optionFilterProp: 'label' }}
                placeholder={t('radar.form.newsPresetPlaceholder')}
                options={NEWS_PRESETS.map((p) => ({ value: p.url, label: p.name }))}
                onChange={(url?: string) => {
                  if (!url) return
                  form.setFieldsValue({ plugin: 'rss', values: { url } })
                  setResolved(null)
                }}
              />
            </Form.Item>
            <Form.Item name="plugin" label={t('radar.form.plugin')}>
              <Select
                options={[
                  { value: AUTO, label: t('radar.form.pluginAuto') },
                  ...plugins.filter((p) => p.canFollow).map((p) => ({ value: p.key, label: t(`radar.plugins.${p.key}`, p.key) })),
                ]}
              />
            </Form.Item>
            {fields.map((f) => (
              <Form.Item
                key={`${pluginKey}-${f.key}`}
                name={['values', f.key]}
                label={t(f.labelKey)}
                initialValue={f.default ?? undefined}
                rules={[{ required: f.required, whitespace: true }]}
                extra={pluginKey === AUTO ? t('radar.form.addressHint') : undefined}
              >
                {f.type === 'number' ? <InputNumber className="w-full" min={0} stringMode /> : <Input onPressEnter={(e) => (e.preventDefault(), find())} />}
              </Form.Item>
            ))}
            <div className="mb-4 flex items-center gap-3">
              <Button onClick={find} loading={resolve.isPending}>
                {t('radar.form.find')}
              </Button>
              {resolved && (
                <div className="flex min-w-0 items-center gap-2 rounded-lg px-2 py-1" style={{ background: token.colorFillTertiary }}>
                  {resolved.iconUrl && <img src={resolved.iconUrl} alt="" onError={(e) => (e.currentTarget.style.display = 'none')} className="h-5 w-5 rounded-sm" />}
                  <span className="truncate">{resolved.name}</span>
                  <Typography.Text type="secondary" className="shrink-0 text-xs">
                    {t(`radar.plugins.${resolved.plugin}`, resolved.plugin)}
                  </Typography.Text>
                </div>
              )}
            </div>
            {resolve.isError && <Alert className="mb-4" type="warning" showIcon title={toErrorMessage(resolve.error, t('radar.resolveError'))} />}
          </>
        )}

        <Form.Item name="delivery" label={t('radar.form.delivery')} extra={t('radar.form.deliveryHint')}>
          <Segmented options={DELIVERIES.map((d) => ({ value: d, label: t(`radar.deliveries.${d}`) }))} />
        </Form.Item>
        <Form.Item name="intervalMinutes" label={t('radar.form.interval')}>
          <Select options={INTERVALS.map((m) => ({ value: m, label: t('radar.everyMinutes', { count: m }) }))} />
        </Form.Item>
        {isYouTube && (
          <div className="grid grid-cols-1 gap-x-4 sm:grid-cols-2">
            <Form.Item name="noShorts" label={t('radar.form.noShorts')} valuePropName="checked">
              <Switch />
            </Form.Item>
            <Form.Item name="noLives" label={t('radar.form.noLives')} valuePropName="checked">
              <Switch />
            </Form.Item>
          </div>
        )}
        {source && (
          <Form.Item name="paused" label={t('radar.form.paused')} valuePropName="checked">
            <Switch />
          </Form.Item>
        )}
      </Form>
    </Modal>
  )
}

function clean(values: Record<string, unknown> | undefined): Record<string, string> {
  return Object.fromEntries(
    Object.entries(values ?? {})
      .filter(([, v]) => v != null && String(v).trim() !== '')
      .map(([k, v]) => [k, String(v).trim()]),
  )
}
