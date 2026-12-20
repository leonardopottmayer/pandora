import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Form, Modal, Segmented, Typography } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import { AccountSelect } from '@/modules/integrations/components/AccountSelect'
import { useImportYouTube } from '../hooks/useRadar'
import { DELIVERIES, YOUTUBE_SCOPE, type Delivery } from '../models'

/** R5: follows every channel a Google account subscribes to. The account needs read access to YouTube. */
export function ImportYouTubeModal({ open, radarId, onClose }: { open: boolean; radarId: string; onClose: () => void }) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const importYouTube = useImportYouTube()
  const [accountId, setAccountId] = useState<string | null>(null)
  const [delivery, setDelivery] = useState<Delivery>('digest')

  async function submit() {
    if (!accountId) return
    try {
      const result = await importYouTube.mutateAsync({ radarId, accountId, delivery })
      message.success(t('radar.imported', { followed: result.followed, already: result.alreadyFollowed }))
      onClose()
    } catch (err) {
      message.error(toErrorMessage(err, t('radar.saveError')))
    }
  }

  return (
    <Modal
      open={open}
      title={t('radar.importYouTubeTitle')}
      onCancel={onClose}
      onOk={submit}
      okText={t('radar.importYouTube')}
      cancelText={t('common.cancel')}
      okButtonProps={{ disabled: !accountId, loading: importYouTube.isPending }}
    >
      <Typography.Paragraph type="secondary">{t('radar.importYouTubeHint')}</Typography.Paragraph>
      <Form layout="vertical">
        <Form.Item label={t('radar.form.googleAccount')}>
          <AccountSelect
            providers={['google']}
            authKind="oauth"
            requiredScopes={[YOUTUBE_SCOPE]}
            value={accountId}
            onChange={setAccountId}
            redirectAfter={`/radar/${radarId}/sources`}
          />
        </Form.Item>
        <Form.Item label={t('radar.form.delivery')}>
          <Segmented value={delivery} onChange={setDelivery} options={DELIVERIES.map((d) => ({ value: d, label: t(`radar.deliveries.${d}`) }))} />
        </Form.Item>
      </Form>
    </Modal>
  )
}
